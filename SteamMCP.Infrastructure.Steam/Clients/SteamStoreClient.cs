using SteamMCP.Application;
using SteamMCP.Domain;

namespace SteamMCP.Infrastructure.Steam;

internal sealed class SteamStoreClient(SteamTransport transport)
{
    private const string StoreSubject = "store";
    private const int MaxStoreCatalogPageSize = 50_000;
    private const int MaxTagSearchCandidatesToInspect = 30;
    private const string StoreAppDetailsEndpoint = "https://store.steampowered.com/api/appdetails";
    private const string StoreTagDictionaryEndpoint = "https://store.steampowered.com/tagdata/populartags/english";
    private const string StoreSearchResultsEndpoint = "https://store.steampowered.com/search/results/";

    private readonly SemaphoreSlim _storeCatalogRefreshLock = new(1, 1);
    private readonly SemaphoreSlim _tagDictionaryRefreshLock = new(1, 1);
    private IReadOnlyList<StoreCatalogAppDto>? _cachedStoreCatalog;
    private DateTimeOffset _cachedStoreCatalogFetchedAt = DateTimeOffset.MinValue;
    private IReadOnlyDictionary<string, int>? _cachedTagDictionary;
    private DateTimeOffset _cachedTagDictionaryFetchedAt = DateTimeOffset.MinValue;

    public async Task<SteamToolResponse> SearchStoreAppsAsync(SearchStoreAppsRequest request, CancellationToken cancellationToken)
    {
        var (catalog, errorResponse) = await GetStoreCatalogAsync(cancellationToken);
        if (errorResponse is not null)
        {
            return errorResponse;
        }

        var normalizedQuery = request.Query.Trim();
        var matches = catalog!
            .Where(app => IsIncludedType(app.Type, request))
            .Where(app => !string.IsNullOrWhiteSpace(app.Name))
            .Where(app => app.Name!.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(app => app.Name!.StartsWith(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            .ThenBy(app => app.Name!.IndexOf(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            .ThenBy(app => app.Name!.Length)
            .ThenBy(app => app.AppId)
            .Take(request.MaxResults)
            .Select(app => new StoreSearchResultData(
                app.AppId,
                app.Name!,
                string.Equals(app.Type, "dlc", StringComparison.OrdinalIgnoreCase) ? "dlc" : null))
            .ToArray();

        return SteamToolResponses.Ok(
            StoreSubject,
            SteamToolTypes.SearchStoreApps,
            new StoreSearchData(matches),
            matches.Length == 0
                ? "No store matches found."
                : $"Returned {matches.Length} store matches.");
    }

    public async Task<SteamToolResponse> SearchStoreAppsByTagsAsync(SearchStoreAppsByTagsRequest request, CancellationToken cancellationToken)
    {
        var requestUri = SteamTransport.BuildRequestUri(
            StoreSearchResultsEndpoint,
            new Dictionary<string, string?>
            {
                ["term"] = request.Query ?? string.Empty,
                ["tags"] = string.Join(',', request.TagIds),
                ["json"] = "1",
                ["ndl"] = "1",
                ["ignore_preferences"] = "1",
                ["force_infinite"] = "1"
            });

        var (payload, errorResponse) = await transport.TryGetAbsolutePayloadAsync<StoreSearchResultsEnvelope>(
            StoreSubject,
            SteamToolTypes.SearchStoreAppsByTags,
            requestUri,
            cancellationToken);

        if (errorResponse is not null)
        {
            return errorResponse;
        }

        var candidateItems = payload?.Items?
            .Select(item =>
            {
                var appId = SteamClientParsers.TryExtractAppIdFromLogo(item.Logo);
                return appId.HasValue ? new StoreSearchCandidate(item.Name, appId.Value) : null;
            })
            .Where(item => item is not null)
            .Cast<StoreSearchCandidate>()
            .DistinctBy(item => item.AppId)
            .Take(Math.Clamp(request.MaxResults * 3, request.MaxResults, MaxTagSearchCandidatesToInspect))
            .ToArray() ?? [];

        if (candidateItems.Length == 0)
        {
            return SteamToolResponses.Ok(
                StoreSubject,
                SteamToolTypes.SearchStoreAppsByTags,
                new StoreSearchData([]),
                "No tag-filtered store matches found.");
        }

        var matches = new List<StoreSearchResultData>(request.MaxResults);

        foreach (var item in candidateItems)
        {
            var (detailsPayload, detailsError) = await FetchStoreAppDetailsAsync([item.AppId], SteamToolTypes.SearchStoreAppsByTags, cancellationToken);
            if (detailsError is not null)
            {
                return detailsError;
            }

            if (!detailsPayload!.TryGetValue(item.AppId.ToString(), out var entry) || !entry.Success || entry.Data is null)
            {
                continue;
            }

            if (!string.Equals(entry.Data.Type, "game", StringComparison.OrdinalIgnoreCase)
                && !(request.IncludeDlc && string.Equals(entry.Data.Type, "dlc", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            matches.Add(new StoreSearchResultData(
                item.AppId,
                item.Name,
                string.Equals(entry.Data.Type, "dlc", StringComparison.OrdinalIgnoreCase) ? "dlc" : null));

            if (matches.Count >= request.MaxResults)
            {
                break;
            }
        }

        return SteamToolResponses.Ok(
            StoreSubject,
            SteamToolTypes.SearchStoreAppsByTags,
            new StoreSearchData(matches),
            matches.Count == 0
                ? "No tag-filtered game matches found."
                : $"Returned {matches.Count} tag-filtered store matches.");
    }

    public async Task<SteamToolResponse> GetStoreAppMetadataAsync(GetStoreAppMetadataRequest request, CancellationToken cancellationToken)
    {
        var appIds = request.AppIds
            .Where(appId => appId > 0)
            .Distinct()
            .ToArray();

        var (tagDictionary, tagDictionaryError) = await GetTagDictionaryAsync(SteamToolTypes.GetStoreAppMetadata, cancellationToken);
        if (tagDictionaryError is not null)
        {
            return tagDictionaryError;
        }

        var (payload, errorResponse) = await FetchStoreAppDetailsAsync(appIds, SteamToolTypes.GetStoreAppMetadata, cancellationToken);
        if (errorResponse is not null)
        {
            return errorResponse;
        }

        var apps = new List<StoreAppMetadataItemData>();

        foreach (var appId in appIds)
        {
            var key = appId.ToString();
            if (!payload!.TryGetValue(key, out var entry) || !entry.Success || entry.Data is null)
            {
                continue;
            }

            var tags = await TryGetStorePageTagsForMetadata(appId, tagDictionary!, cancellationToken);
            apps.Add(SteamClientParsers.ToStoreAppMetadata(entry.Data, tags));
        }

        if (apps.Count == 0)
        {
            return SteamToolResponses.Blocked(
                StoreSubject,
                SteamToolTypes.GetStoreAppMetadata,
                SteamReasonCodes.AppNotFound,
                "Steam store metadata was not found for the requested appIds.");
        }

        return SteamToolResponses.Ok(
            StoreSubject,
            SteamToolTypes.GetStoreAppMetadata,
            new StoreAppMetadataData(apps),
            apps.Count == 1
                ? "Returned store metadata for 1 app."
                : $"Returned store metadata for {apps.Count} apps.");
    }

    private async Task<(IReadOnlyList<StoreCatalogAppDto>? Catalog, SteamToolResponse? ErrorResponse)> GetStoreCatalogAsync(CancellationToken cancellationToken)
    {
        if (transport.Options.CacheEnabled && HasFreshStoreCatalog())
        {
            return (_cachedStoreCatalog, null);
        }

        await _storeCatalogRefreshLock.WaitAsync(cancellationToken);
        try
        {
            if (transport.Options.CacheEnabled && HasFreshStoreCatalog())
            {
                return (_cachedStoreCatalog, null);
            }

            var allApps = new List<StoreCatalogAppDto>();
            int? lastAppId = null;

            while (true)
            {
                var (payload, errorResponse) = await transport.TryGetPayloadAsync<StoreAppListEnvelope>(
                    StoreSubject,
                    SteamToolTypes.SearchStoreApps,
                    "IStoreService/GetAppList/v1/",
                    new Dictionary<string, string?>
                    {
                        ["key"] = transport.Options.ApiKey,
                        ["include_games"] = "true",
                        ["include_dlc"] = "true",
                        ["include_software"] = "false",
                        ["include_videos"] = "false",
                        ["include_hardware"] = "false",
                        ["max_results"] = MaxStoreCatalogPageSize.ToString(),
                        ["last_appid"] = lastAppId?.ToString()
                    },
                    cancellationToken);

                if (errorResponse is not null)
                {
                    return (null, errorResponse);
                }

                var pageApps = payload?.Response?.Apps?
                    .Where(app => !string.IsNullOrWhiteSpace(app.Name))
                    .ToArray() ?? [];

                if (pageApps.Length == 0)
                {
                    break;
                }

                allApps.AddRange(pageApps);

                var nextLastAppId = payload?.Response?.LastAppId;
                var shouldContinue = payload?.Response?.HaveMoreResults == true
                    || (pageApps.Length >= MaxStoreCatalogPageSize && nextLastAppId.HasValue && nextLastAppId != lastAppId);

                if (!shouldContinue)
                {
                    break;
                }

                lastAppId = nextLastAppId;
            }

            var catalog = allApps
                .GroupBy(app => app.AppId)
                .Select(group => group.First())
                .ToArray();

            _cachedStoreCatalog = catalog;
            _cachedStoreCatalogFetchedAt = DateTimeOffset.UtcNow;

            return (catalog, null);
        }
        finally
        {
            _storeCatalogRefreshLock.Release();
        }
    }

    private async Task<(IReadOnlyDictionary<string, int>? Dictionary, SteamToolResponse? ErrorResponse)> GetTagDictionaryAsync(
        string toolType,
        CancellationToken cancellationToken)
    {
        if (transport.Options.CacheEnabled && HasFreshTagDictionary())
        {
            return (_cachedTagDictionary, null);
        }

        await _tagDictionaryRefreshLock.WaitAsync(cancellationToken);
        try
        {
            if (transport.Options.CacheEnabled && HasFreshTagDictionary())
            {
                return (_cachedTagDictionary, null);
            }

            var (payload, errorResponse) = await transport.TryGetAbsolutePayloadAsync<IReadOnlyList<StorePopularTagDto>>(
                StoreSubject,
                toolType,
                StoreTagDictionaryEndpoint,
                cancellationToken);

            if (errorResponse is not null)
            {
                return (null, errorResponse);
            }

            var dictionary = payload!
                .Where(tag => !string.IsNullOrWhiteSpace(tag.Name))
                .GroupBy(tag => tag.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First().TagId, StringComparer.OrdinalIgnoreCase);

            _cachedTagDictionary = dictionary;
            _cachedTagDictionaryFetchedAt = DateTimeOffset.UtcNow;

            return (dictionary, null);
        }
        finally
        {
            _tagDictionaryRefreshLock.Release();
        }
    }

    private async Task<(Dictionary<string, StoreAppDetailsEnvelope>? Payload, SteamToolResponse? ErrorResponse)> FetchStoreAppDetailsAsync(
        IReadOnlyList<int> appIds,
        string toolType,
        CancellationToken cancellationToken)
    {
        var combinedPayload = new Dictionary<string, StoreAppDetailsEnvelope>(StringComparer.Ordinal);

        foreach (var appId in appIds)
        {
            var requestUri = SteamTransport.BuildRequestUri(
                StoreAppDetailsEndpoint,
                new Dictionary<string, string?>
                {
                    ["appids"] = appId.ToString(),
                    ["cc"] = "us",
                    ["l"] = "english",
                    ["filters"] = "basic,categories,genres,developers,publishers,short_description"
                });

            var (payload, errorResponse) = await transport.TryGetAbsolutePayloadAsync<Dictionary<string, StoreAppDetailsEnvelope>>(
                StoreSubject,
                toolType,
                requestUri,
                cancellationToken);

            if (errorResponse is not null)
            {
                return (null, errorResponse);
            }

            foreach (var entry in payload!)
            {
                combinedPayload[entry.Key] = entry.Value;
            }
        }

        return (combinedPayload, null);
    }

    private async Task<IReadOnlyList<StoreTagData>?> TryGetStorePageTagsForMetadata(
        int appId,
        IReadOnlyDictionary<string, int> tagDictionary,
        CancellationToken cancellationToken)
    {
        var pageUri = $"https://store.steampowered.com/app/{appId}/?l=english";
        var (html, errorResponse) = await transport.TryGetStorePageTextAsync(
            StoreSubject,
            SteamToolTypes.GetStoreAppMetadata,
            pageUri,
            cancellationToken);

        if (errorResponse is not null || string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var tags = SteamClientParsers.ParseVisibleStoreTags(html, tagDictionary);
        return tags.Count > 0 ? tags : null;
    }

    private bool HasFreshStoreCatalog() =>
        _cachedStoreCatalog is not null
        && DateTimeOffset.UtcNow - _cachedStoreCatalogFetchedAt < TimeSpan.FromMinutes(transport.Options.CacheTtlMinutes);

    private bool HasFreshTagDictionary() =>
        _cachedTagDictionary is not null
        && DateTimeOffset.UtcNow - _cachedTagDictionaryFetchedAt < TimeSpan.FromMinutes(transport.Options.CacheTtlMinutes);

    private static bool IsIncludedType(string? type, SearchStoreAppsRequest request) =>
        type?.ToLowerInvariant() switch
        {
            "game" => true,
            "dlc" => request.IncludeDlc,
            null => true,
            _ => false
        };
}