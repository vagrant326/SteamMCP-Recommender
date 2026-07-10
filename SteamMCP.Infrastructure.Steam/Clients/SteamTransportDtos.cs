using System.Text.Json.Serialization;

namespace SteamMCP.Infrastructure.Steam;

internal sealed record ResolveVanityEnvelope([property: JsonPropertyName("response")] ResolveVanityPayload? Response);

internal sealed record ResolveVanityPayload(
    [property: JsonPropertyName("success")] int Success,
    [property: JsonPropertyName("steamid")] string? SteamId,
    [property: JsonPropertyName("message")] string? Message);

internal sealed record GetPlayerSummariesEnvelope([property: JsonPropertyName("response")] GetPlayerSummariesPayload? Response);

internal sealed record GetPlayerSummariesPayload([property: JsonPropertyName("players")] IReadOnlyList<SteamPlayerDto>? Players);

internal sealed record SteamPlayerDto(
    [property: JsonPropertyName("steamid")] string SteamId,
    [property: JsonPropertyName("communityvisibilitystate")] int CommunityVisibilityState,
    [property: JsonPropertyName("personaname")] string PersonaName,
    [property: JsonPropertyName("profileurl")] string ProfileUrl,
    [property: JsonPropertyName("avatar")] string? Avatar,
    [property: JsonPropertyName("avatarmedium")] string? AvatarMedium,
    [property: JsonPropertyName("avatarfull")] string? AvatarFull);

internal sealed record OwnedGamesEnvelope([property: JsonPropertyName("response")] OwnedGamesPayload? Response);

internal sealed record OwnedGamesPayload(
    [property: JsonPropertyName("game_count")] int? GameCount,
    [property: JsonPropertyName("games")] IReadOnlyList<OwnedGameDto>? Games);

internal sealed record OwnedGameDto(
    [property: JsonPropertyName("appid")] int AppId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("playtime_forever")] int PlaytimeForever,
    [property: JsonPropertyName("rtime_last_played")] long? LastPlayedUnixTime);

internal sealed record WishlistItemCountEnvelope([property: JsonPropertyName("response")] WishlistItemCountPayload? Response);

internal sealed record WishlistItemCountPayload([property: JsonPropertyName("count")] int? Count);

internal sealed record WishlistItemsEnvelope([property: JsonPropertyName("response")] WishlistItemsPayload? Response);

internal sealed record WishlistItemsPayload([property: JsonPropertyName("items")] IReadOnlyList<WishlistItemDto>? Items);

internal sealed record WishlistItemDto(
    [property: JsonPropertyName("appid")] int AppId,
    [property: JsonPropertyName("priority")] int Priority,
    [property: JsonPropertyName("date_added")] long? DateAddedUnixTime,
    [property: JsonPropertyName("store_item")] WishlistStoreItemDto? StoreItem);

internal sealed record WishlistStoreItemDto(
    [property: JsonPropertyName("visible")] bool? Visible,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("tagids")] IReadOnlyList<int>? TagIds);

internal sealed record RecentlyPlayedGamesEnvelope([property: JsonPropertyName("response")] RecentlyPlayedGamesPayload? Response);

internal sealed record RecentlyPlayedGamesPayload(
    [property: JsonPropertyName("total_count")] int? TotalCount,
    [property: JsonPropertyName("games")] IReadOnlyList<RecentlyPlayedGameDto>? Games);

internal sealed record RecentlyPlayedGameDto(
    [property: JsonPropertyName("appid")] int AppId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("playtime_2weeks")] int PlaytimeTwoWeeks,
    [property: JsonPropertyName("playtime_forever")] int PlaytimeForever);

internal sealed record StoreAppListEnvelope([property: JsonPropertyName("response")] StoreAppListPayload? Response);

internal sealed record StoreAppListPayload(
    [property: JsonPropertyName("apps")] IReadOnlyList<StoreCatalogAppDto>? Apps,
    [property: JsonPropertyName("last_appid")] int? LastAppId,
    [property: JsonPropertyName("have_more_results")] bool? HaveMoreResults);

internal sealed record StoreCatalogAppDto(
    [property: JsonPropertyName("appid")] int AppId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("type")] string? Type);

internal sealed record StoreAppDetailsEnvelope(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("data")] StoreAppDetailsDto? Data);

internal sealed record StoreAppDetailsDto(
    [property: JsonPropertyName("steam_appid")] int SteamAppId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("is_free")] bool IsFree,
    [property: JsonPropertyName("short_description")] string? ShortDescription,
    [property: JsonPropertyName("controller_support")] string? ControllerSupport,
    [property: JsonPropertyName("categories")] IReadOnlyList<StoreDescriptorDto>? Categories,
    [property: JsonPropertyName("genres")] IReadOnlyList<StoreDescriptorDto>? Genres,
    [property: JsonPropertyName("developers")] IReadOnlyList<string>? Developers,
    [property: JsonPropertyName("publishers")] IReadOnlyList<string>? Publishers);

internal sealed record StoreDescriptorDto(
    [property: JsonPropertyName("description")] string? Description);

internal sealed record StorePopularTagDto(
    [property: JsonPropertyName("tagid")] int TagId,
    [property: JsonPropertyName("name")] string Name);

internal sealed record StoreSearchResultsEnvelope(
    [property: JsonPropertyName("items")] IReadOnlyList<StoreSearchResultsItemDto>? Items);

internal sealed record StoreSearchResultsItemDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("logo")] string? Logo);

internal sealed record StoreSearchCandidate(string Name, int AppId);