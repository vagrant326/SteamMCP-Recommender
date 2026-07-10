using System.Buffers.Binary;
using System.Globalization;
using SteamMCP.Application;
using SteamMCP.Domain;

namespace SteamMCP.Infrastructure.Steam;

internal sealed class SteamProfileClient(SteamTransport transport)
{
    private const int MaxCommunityReviewPages = 10;
    private const int MaxWishlistTagIds = 10;
    private const string WishlistItemCountEndpoint = "https://api.steampowered.com/IWishlistService/GetWishlistItemCount/v1";
    private const string WishlistItemsEndpoint = "https://api.steampowered.com/IWishlistService/GetWishlistSortedFiltered/v1";

    public Task<SteamToolResponse> ResolveProfileAsync(ParsedSteamProfileInput input, CancellationToken cancellationToken)
    {
        if (input.SteamId is not null)
        {
            var normalizedData = new ResolvedProfileData(
                input.OriginalInput,
                input.SteamId,
                input.Kind.ToString(),
                input.VanityId);

            return Task.FromResult(
                SteamToolResponses.Ok(
                    input.SteamId,
                    SteamToolTypes.ResolveProfileToSteamId64,
                    normalizedData,
                    "Input normalized to steamId64."));
        }

        return ResolveVanityAsync(input, cancellationToken);
    }

    public async Task<SteamToolResponse> GetPlayerSummaryAsync(string steamId, CancellationToken cancellationToken)
    {
        var (player, errorResponse) = await GetPlayerAsync(steamId, SteamToolTypes.GetPlayerSummary, cancellationToken);
        if (errorResponse is not null)
        {
            return errorResponse;
        }

        var summaryData = new PlayerSummaryData(
            player!.PersonaName,
            player.ProfileUrl,
            SteamClientParsers.MapVisibilityState(player.CommunityVisibilityState),
            player.AvatarFull ?? player.AvatarMedium ?? player.Avatar);

        return SteamToolResponses.Ok(
            steamId,
            SteamToolTypes.GetPlayerSummary,
            summaryData,
            "Retrieved Steam player summary.");
    }

    public async Task<SteamToolResponse> GetOwnedGamesAsync(GetOwnedGamesRequest request, CancellationToken cancellationToken)
    {
        var steamId = request.SteamId;
        var (_, errorResponse) = await GetPlayerAsync(steamId, SteamToolTypes.GetOwnedGames, cancellationToken);
        if (errorResponse is not null)
        {
            return errorResponse;
        }

        var (payload, requestError) = await transport.TryGetPayloadAsync<OwnedGamesEnvelope>(
            steamId,
            SteamToolTypes.GetOwnedGames,
            "IPlayerService/GetOwnedGames/v0001/",
            new Dictionary<string, string?>
            {
                ["key"] = transport.Options.ApiKey,
                ["steamid"] = steamId,
                ["include_appinfo"] = "true",
                ["include_played_free_games"] = "true"
            },
            cancellationToken);

        if (requestError is not null)
        {
            return requestError;
        }

        if (payload?.Response?.GameCount is null)
        {
            return SteamToolResponses.Blocked(
                steamId,
                SteamToolTypes.GetOwnedGames,
                SteamReasonCodes.OwnedGamesHidden,
                "Owned games are hidden or unavailable for this profile.");
        }

        var reviewSentiments = await TryGetPublicReviewSentimentsAsync(steamId, cancellationToken);

        var allGames = payload.Response.Games?
            .Select(game => new OwnedGameData(
                game.AppId,
                string.IsNullOrWhiteSpace(game.Name) ? $"App {game.AppId}" : game.Name,
                SteamClientParsers.ToRoundedHours(game.PlaytimeForever),
                SteamClientParsers.ToCompactUtcDate(game.LastPlayedUnixTime),
                reviewSentiments is not null && reviewSentiments.TryGetValue(game.AppId, out var userReview)
                    ? userReview
                    : null))
            .ToArray() ?? [];

        var games = allGames
            .OrderByDescending(game => game.HoursPlayed)
            .ThenBy(game => game.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(game => game.AppId)
            .Skip(request.Offset)
            .Take(request.MaxResults)
            .ToArray();

        var totalCount = allGames.Length;
        var hasMore = request.Offset + games.Length < totalCount;

        return SteamToolResponses.Ok(
            steamId,
            SteamToolTypes.GetOwnedGames,
            new OwnedGamesData(totalCount, request.Offset, games.Length, hasMore, games),
            games.Length == 0
                ? "No visible owned games were returned for this profile."
                : hasMore
                    ? $"Returned {games.Length} owned games out of {totalCount}. More games are available; increase offset to continue."
                    : $"Returned {games.Length} owned games out of {totalCount}.");
    }

    public async Task<SteamToolResponse> GetWishlistAsync(GetWishlistRequest request, CancellationToken cancellationToken)
    {
        var steamId = request.SteamId;

        var (countPayload, countError) = await transport.TryGetAbsolutePayloadAsync<WishlistItemCountEnvelope>(
            steamId,
            SteamToolTypes.GetWishlist,
            BuildWishlistRequestUri(WishlistItemCountEndpoint, steamId),
            cancellationToken);

        if (countError is not null)
        {
            return countError;
        }

        if ((countPayload?.Response?.Count ?? 0) <= 0)
        {
            return SteamToolResponses.Ok(
                steamId,
                SteamToolTypes.GetWishlist,
                new WishlistData(0, request.Offset, 0, false, []),
                "No public wishlist items were returned for this profile. The wishlist may be empty or not publicly accessible.");
        }

        var (itemsPayload, itemsError) = await transport.TryGetAbsolutePayloadAsync<WishlistItemsEnvelope>(
            steamId,
            SteamToolTypes.GetWishlist,
            BuildWishlistRequestUri(WishlistItemsEndpoint, steamId),
            cancellationToken);

        if (itemsError is not null)
        {
            return itemsError;
        }

        var allItems = itemsPayload?.Response?.Items?
            .Where(item => item.AppId > 0 && item.StoreItem?.Visible != false)
            .Select((item, index) => new WishlistItemData(
                index + 1,
                item.AppId,
                string.IsNullOrWhiteSpace(item.StoreItem?.Name) ? $"App {item.AppId}" : item.StoreItem!.Name!,
                SteamClientParsers.ToCompactUtcDate(item.DateAddedUnixTime),
                item.Priority > 0 ? item.Priority : null,
                SteamClientParsers.ToDistinctPositiveIntegers(item.StoreItem?.TagIds, MaxWishlistTagIds)))
            .ToArray() ?? [];

        var items = allItems
            .Skip(request.Offset)
            .Take(request.MaxResults)
            .ToArray();

        var totalCount = allItems.Length;
        var hasMore = request.Offset + items.Length < totalCount;

        return SteamToolResponses.Ok(
            steamId,
            SteamToolTypes.GetWishlist,
            new WishlistData(totalCount, request.Offset, items.Length, hasMore, items),
            items.Length == 0
                ? totalCount == 0
                    ? "No public wishlist items were returned for this profile. The wishlist may be empty or not publicly accessible."
                    : "No wishlist items were returned for the requested page. Reduce the offset to fetch visible wishlist entries."
                : hasMore
                    ? $"Returned {items.Length} wishlist items out of {totalCount}. More wishlist items are available; increase offset to continue."
                    : $"Returned {items.Length} wishlist items out of {totalCount}.");
    }

    public async Task<SteamToolResponse> GetRecentlyPlayedGamesAsync(string steamId, CancellationToken cancellationToken)
    {
        var (_, errorResponse) = await GetPlayerAsync(steamId, SteamToolTypes.GetRecentlyPlayedGames, cancellationToken);
        if (errorResponse is not null)
        {
            return errorResponse;
        }

        var (payload, requestError) = await transport.TryGetPayloadAsync<RecentlyPlayedGamesEnvelope>(
            steamId,
            SteamToolTypes.GetRecentlyPlayedGames,
            "IPlayerService/GetRecentlyPlayedGames/v0001/",
            new Dictionary<string, string?>
            {
                ["key"] = transport.Options.ApiKey,
                ["steamid"] = steamId,
                ["count"] = "0"
            },
            cancellationToken);

        if (requestError is not null)
        {
            return requestError;
        }

        if (payload?.Response?.TotalCount is null)
        {
            return SteamToolResponses.Blocked(
                steamId,
                SteamToolTypes.GetRecentlyPlayedGames,
                SteamReasonCodes.RecentGamesHidden,
                "Recently played games are hidden or unavailable for this profile.");
        }

        var games = payload.Response.Games?
            .Select(game => new RecentlyPlayedGameData(
                game.AppId,
                string.IsNullOrWhiteSpace(game.Name) ? $"App {game.AppId}" : game.Name,
                SteamClientParsers.ToRoundedHours(game.PlaytimeTwoWeeks),
                SteamClientParsers.ToRoundedHours(game.PlaytimeForever)))
            .ToArray() ?? [];

        return SteamToolResponses.Ok(
            steamId,
            SteamToolTypes.GetRecentlyPlayedGames,
            new RecentlyPlayedGamesData(games),
            games.Length == 0
                ? "No recently played games were returned for this profile."
                : $"Returned {games.Length} recently played games.");
    }

    public async Task<SteamToolResponse> GetProfileDataAvailabilityAsync(string steamId, CancellationToken cancellationToken)
    {
        var (player, playerError) = await GetPlayerAsync(steamId, SteamToolTypes.GetProfileDataAvailability, cancellationToken);
        if (playerError is not null)
        {
            return playerError;
        }

        var (ownedGamesPayload, ownedGamesError) = await transport.TryGetPayloadAsync<OwnedGamesEnvelope>(
            steamId,
            SteamToolTypes.GetProfileDataAvailability,
            "IPlayerService/GetOwnedGames/v0001/",
            new Dictionary<string, string?>
            {
                ["key"] = transport.Options.ApiKey,
                ["steamid"] = steamId,
                ["include_appinfo"] = "false",
                ["include_played_free_games"] = "true"
            },
            cancellationToken);

        if (ownedGamesError is not null)
        {
            return ownedGamesError;
        }

        var (recentlyPlayedPayload, recentlyPlayedError) = await transport.TryGetPayloadAsync<RecentlyPlayedGamesEnvelope>(
            steamId,
            SteamToolTypes.GetProfileDataAvailability,
            "IPlayerService/GetRecentlyPlayedGames/v0001/",
            new Dictionary<string, string?>
            {
                ["key"] = transport.Options.ApiKey,
                ["steamid"] = steamId,
                ["count"] = "1"
            },
            cancellationToken);

        if (recentlyPlayedError is not null)
        {
            return recentlyPlayedError;
        }

        var availability = new ProfileAvailabilityData(
            Profile: player!.CommunityVisibilityState >= 3 ? "visible" : "hidden",
            PlayerSummary: "visible",
            OwnedGames: ownedGamesPayload?.Response?.GameCount is null ? "hidden" : "visible",
            RecentlyPlayedGames: recentlyPlayedPayload?.Response?.TotalCount is null ? "hidden" : "visible",
            Inventory: "unsupported");

        var summary = $"Profile: {availability.Profile}; owned games: {availability.OwnedGames}; recently played games: {availability.RecentlyPlayedGames}.";

        return SteamToolResponses.Ok(
            steamId,
            SteamToolTypes.GetProfileDataAvailability,
            availability,
            summary);
    }

    private async Task<SteamToolResponse> ResolveVanityAsync(ParsedSteamProfileInput input, CancellationToken cancellationToken)
    {
        var vanityId = input.VanityId ?? "unknown";

        var (payload, errorResponse) = await transport.TryGetPayloadAsync<ResolveVanityEnvelope>(
            vanityId,
            SteamToolTypes.ResolveProfileToSteamId64,
            "ISteamUser/ResolveVanityURL/v0001/",
            new Dictionary<string, string?>
            {
                ["key"] = transport.Options.ApiKey,
                ["vanityurl"] = vanityId,
                ["url_type"] = "1"
            },
            cancellationToken);

        if (errorResponse is not null)
        {
            return errorResponse;
        }

        var steamId = payload?.Response?.SteamId;
        if (payload?.Response?.Success == 1 && steamId is not null && SteamInputParser.IsSteamId64(steamId))
        {
            return SteamToolResponses.Ok(
                steamId,
                SteamToolTypes.ResolveProfileToSteamId64,
                new ResolvedProfileData(input.OriginalInput, steamId, input.Kind.ToString(), vanityId),
                "Resolved vanity input to steamId64.");
        }

        return SteamToolResponses.Blocked(
            vanityId,
            SteamToolTypes.ResolveProfileToSteamId64,
            SteamReasonCodes.UserNotFound,
            payload?.Response?.Message ?? "Steam could not resolve the supplied vanity identifier.");
    }

    private async Task<(SteamPlayerDto? Player, SteamToolResponse? ErrorResponse)> GetPlayerAsync(
        string steamId,
        string toolType,
        CancellationToken cancellationToken)
    {
        var (payload, errorResponse) = await transport.TryGetPayloadAsync<GetPlayerSummariesEnvelope>(
            steamId,
            toolType,
            "ISteamUser/GetPlayerSummaries/v0002/",
            new Dictionary<string, string?>
            {
                ["key"] = transport.Options.ApiKey,
                ["steamids"] = steamId
            },
            cancellationToken);

        if (errorResponse is not null)
        {
            return (null, errorResponse);
        }

        var player = payload?.Response?.Players?.FirstOrDefault();
        if (player is null)
        {
            return (
                null,
                SteamToolResponses.Blocked(
                    steamId,
                    toolType,
                    SteamReasonCodes.UserNotFound,
                    "Steam profile was not found."));
        }

        return (player, null);
    }

    private async Task<IReadOnlyDictionary<int, string>?> TryGetPublicReviewSentimentsAsync(
        string steamId,
        CancellationToken cancellationToken)
    {
        var sentiments = new Dictionary<int, string>();

        for (var pageNumber = 1; pageNumber <= MaxCommunityReviewPages; pageNumber++)
        {
            var pageUri = $"https://steamcommunity.com/profiles/{steamId}/recommended/?p={pageNumber}";
            var (html, errorResponse) = await transport.TryGetAbsoluteTextAsync(
                steamId,
                SteamToolTypes.GetOwnedGames,
                pageUri,
                cancellationToken);

            if (errorResponse is not null || string.IsNullOrWhiteSpace(html))
            {
                break;
            }

            if (html.Contains("This profile is private", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            var pageSentiments = SteamClientParsers.ParsePublicReviewSentiments(html);
            if (pageSentiments.Count == 0)
            {
                break;
            }

            foreach (var (appId, reviewSentiment) in pageSentiments)
            {
                sentiments.TryAdd(appId, reviewSentiment);
            }
        }

        return sentiments.Count > 0 ? sentiments : null;
    }

    private static string BuildWishlistRequestUri(string endpoint, string steamId)
    {
        var payload = new List<byte>(48)
        {
            0x09
        };

        Span<byte> steamIdBytes = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(
            steamIdBytes,
            ulong.Parse(steamId, CultureInfo.InvariantCulture));

        foreach (var steamIdByte in steamIdBytes)
        {
            payload.Add(steamIdByte);
        }

        payload.AddRange(
        [
            0x10, 0x01,
            0x12, 0x0D, 0x0A, 0x07, (byte)'e', (byte)'n', (byte)'g', (byte)'l', (byte)'i', (byte)'s', (byte)'h', 0x1A, 0x02, (byte)'U', (byte)'S',
            0x1A, 0x0C, 0x08, 0x01, 0x10, 0x01, 0x18, 0x01, 0x30, 0x01, 0x40, 0x14, 0x48, 0x01,
            0x2A, 0x06, 0xC8, 0x01, 0x04, 0xC8, 0x01, 0x03,
            0x30, 0x00,
            0x38, 0x14
        ]);

        return SteamTransport.BuildRequestUri(
            endpoint,
            new Dictionary<string, string?>
            {
                ["format"] = "json",
                ["origin"] = "https://store.steampowered.com",
                ["input_protobuf_encoded"] = Convert.ToBase64String(payload.ToArray())
            });
    }
}