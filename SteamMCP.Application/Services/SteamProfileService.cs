using SteamMCP.Domain;

namespace SteamMCP.Application;

public sealed class SteamProfileService(ISteamApiClient steamApiClient) : ISteamProfileService
{
    private const string UnknownSteamId = "unknown";
    private const string StoreSubject = "store";

    public Task<SteamToolResponse> ResolveProfileAsync(ResolveProfileRequest request, CancellationToken cancellationToken)
    {
        var parsedInput = SteamInputParser.ParseProfileInput(request.ProfileInput);
        if (!parsedInput.IsSupported)
        {
            return Task.FromResult(
                SteamToolResponses.Blocked(
                    UnknownSteamId,
                    SteamToolTypes.ResolveProfileToSteamId64,
                    SteamReasonCodes.UnsupportedIdentifier,
                    "Only steamId64 values, vanity IDs, and supported steamcommunity profile URLs are accepted."));
        }

        return steamApiClient.ResolveProfileAsync(parsedInput, cancellationToken);
    }

    public Task<SteamToolResponse> GetPlayerSummaryAsync(SteamIdRequest request, CancellationToken cancellationToken) =>
        ExecuteSteamIdRequestAsync(request, SteamToolTypes.GetPlayerSummary, steamApiClient.GetPlayerSummaryAsync, cancellationToken);

    public Task<SteamToolResponse> GetOwnedGamesAsync(GetOwnedGamesRequest request, CancellationToken cancellationToken)
    {
        var steamId = request.SteamId.Trim();
        if (!SteamInputParser.IsSteamId64(steamId))
        {
            return Task.FromResult(
                SteamToolResponses.Blocked(
                    steamId,
                    SteamToolTypes.GetOwnedGames,
                    SteamReasonCodes.InvalidSteamId,
                    "This tool requires a canonical steamId64 value."));
        }

        var normalizedRequest = request with
        {
            SteamId = steamId,
            Offset = Math.Max(request.Offset, 0),
            MaxResults = Math.Clamp(request.MaxResults, 1, 100)
        };

        return steamApiClient.GetOwnedGamesAsync(normalizedRequest, cancellationToken);
    }

    public Task<SteamToolResponse> GetWishlistAsync(GetWishlistRequest request, CancellationToken cancellationToken)
    {
        var steamId = request.SteamId.Trim();
        if (!SteamInputParser.IsSteamId64(steamId))
        {
            return Task.FromResult(
                SteamToolResponses.Blocked(
                    steamId,
                    SteamToolTypes.GetWishlist,
                    SteamReasonCodes.InvalidSteamId,
                    "This tool requires a canonical steamId64 value."));
        }

        var normalizedRequest = request with
        {
            SteamId = steamId,
            Offset = Math.Max(request.Offset, 0),
            MaxResults = Math.Clamp(request.MaxResults, 1, 100)
        };

        return steamApiClient.GetWishlistAsync(normalizedRequest, cancellationToken);
    }

    public Task<SteamToolResponse> GetRecentlyPlayedGamesAsync(SteamIdRequest request, CancellationToken cancellationToken) =>
        ExecuteSteamIdRequestAsync(request, SteamToolTypes.GetRecentlyPlayedGames, steamApiClient.GetRecentlyPlayedGamesAsync, cancellationToken);

    public Task<SteamToolResponse> GetProfileDataAvailabilityAsync(SteamIdRequest request, CancellationToken cancellationToken) =>
        ExecuteSteamIdRequestAsync(request, SteamToolTypes.GetProfileDataAvailability, steamApiClient.GetProfileDataAvailabilityAsync, cancellationToken);

    public Task<SteamToolResponse> SearchStoreAppsAsync(SearchStoreAppsRequest request, CancellationToken cancellationToken)
    {
        var query = request.Query.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            return Task.FromResult(
                SteamToolResponses.Blocked(
                    StoreSubject,
                    SteamToolTypes.SearchStoreApps,
                    SteamReasonCodes.InsufficientData,
                    "A non-empty search query is required."));
        }

        var normalizedRequest = request with
        {
            Query = query,
            MaxResults = Math.Clamp(request.MaxResults, 1, 50)
        };

        return steamApiClient.SearchStoreAppsAsync(normalizedRequest, cancellationToken);
    }

    public Task<SteamToolResponse> SearchStoreAppsByTagsAsync(SearchStoreAppsByTagsRequest request, CancellationToken cancellationToken)
    {
        var tagIds = request.TagIds
            .Where(tagId => tagId > 0)
            .Distinct()
            .Take(10)
            .ToArray();

        if (tagIds.Length == 0)
        {
            return Task.FromResult(
                SteamToolResponses.Blocked(
                    StoreSubject,
                    SteamToolTypes.SearchStoreAppsByTags,
                    SteamReasonCodes.InsufficientData,
                    "At least one positive tagId is required."));
        }

        var normalizedRequest = request with
        {
            TagIds = tagIds,
            Query = string.IsNullOrWhiteSpace(request.Query) ? null : request.Query.Trim(),
            MaxResults = Math.Clamp(request.MaxResults, 1, 50)
        };

        return steamApiClient.SearchStoreAppsByTagsAsync(normalizedRequest, cancellationToken);
    }

    public Task<SteamToolResponse> GetStoreAppMetadataAsync(GetStoreAppMetadataRequest request, CancellationToken cancellationToken)
    {
        var appIds = request.AppIds
            .Where(appId => appId > 0)
            .Distinct()
            .Take(25)
            .ToArray();

        if (appIds.Length == 0)
        {
            return Task.FromResult(
                SteamToolResponses.Blocked(
                    StoreSubject,
                    SteamToolTypes.GetStoreAppMetadata,
                    SteamReasonCodes.InsufficientData,
                    "A non-empty list of positive appIds is required."));
        }

        return steamApiClient.GetStoreAppMetadataAsync(new GetStoreAppMetadataRequest(appIds), cancellationToken);
    }

    private static Task<SteamToolResponse> ExecuteSteamIdRequestAsync(
        SteamIdRequest request,
        string toolType,
        Func<string, CancellationToken, Task<SteamToolResponse>> operation,
        CancellationToken cancellationToken)
    {
        var steamId = request.SteamId.Trim();
        if (!SteamInputParser.IsSteamId64(steamId))
        {
            return Task.FromResult(
                SteamToolResponses.Blocked(
                    steamId,
                    toolType,
                    SteamReasonCodes.InvalidSteamId,
                    "This tool requires a canonical steamId64 value."));
        }

        return operation(steamId, cancellationToken);
    }
}