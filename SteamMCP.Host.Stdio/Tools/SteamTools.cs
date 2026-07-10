using System.ComponentModel;
using ModelContextProtocol.Server;
using SteamMCP.Application;
using SteamMCP.Domain;

namespace SteamMCP.Host.Stdio.Tools;

[McpServerToolType]
public sealed class SteamTools(ISteamProfileService steamProfileService)
{
    [McpServerTool, Description("Normalizes supported Steam profile identifiers to a canonical steamId64.")]
    public Task<SteamToolResponse> steam_resolve_profile_to_steamid64(
        [Description("Supported values: steamId64, vanity/public ID, steamcommunity.com/id/... URL, or steamcommunity.com/profiles/... URL.")]
        string profileInput,
        CancellationToken cancellationToken) =>
        steamProfileService.ResolveProfileAsync(new ResolveProfileRequest(profileInput), cancellationToken);

    [McpServerTool, Description("Gets the Steam player summary for a canonical steamId64.")]
    public Task<SteamToolResponse> steam_get_player_summary(
        [Description("Canonical steamId64 for the profile being queried.")]
        string steamId,
        CancellationToken cancellationToken) =>
        steamProfileService.GetPlayerSummaryAsync(new SteamIdRequest(steamId), cancellationToken);

    [McpServerTool, Description("Gets a compact owned-games slice for a canonical steamId64.")]
    public Task<SteamToolResponse> steam_get_owned_games(
        [Description("Canonical steamId64 for the profile being queried.")]
        string steamId,
        [Description("Zero-based offset into the owned-games list after sorting by playtime descending. Defaults to 0.")]
        int? offset,
        [Description("Maximum number of owned games to return. Defaults to 100 and is capped at 100.")]
        int? maxResults,
        CancellationToken cancellationToken) =>
        steamProfileService.GetOwnedGamesAsync(
            new GetOwnedGamesRequest(
                steamId,
                offset ?? 0,
                maxResults ?? 100),
            cancellationToken);

    [McpServerTool, Description("Gets a compact public wishlist slice for a canonical steamId64.")]
    public Task<SteamToolResponse> steam_get_wishlist(
        [Description("Canonical steamId64 for the profile being queried.")]
        string steamId,
        [Description("Zero-based offset into the visible wishlist order. Defaults to 0.")]
        int? offset,
        [Description("Maximum number of wishlist items to return. Defaults to 50 and is capped at 100.")]
        int? maxResults,
        CancellationToken cancellationToken) =>
        steamProfileService.GetWishlistAsync(
            new GetWishlistRequest(
                steamId,
                offset ?? 0,
                maxResults ?? 50),
            cancellationToken);

    [McpServerTool, Description("Gets recently played Steam games for a canonical steamId64.")]
    public Task<SteamToolResponse> steam_get_recently_played_games(
        [Description("Canonical steamId64 for the profile being queried.")]
        string steamId,
        CancellationToken cancellationToken) =>
        steamProfileService.GetRecentlyPlayedGamesAsync(new SteamIdRequest(steamId), cancellationToken);

    [McpServerTool, Description("Reports data availability states for a canonical steamId64.")]
    public Task<SteamToolResponse> steam_get_profile_data_availability(
        [Description("Canonical steamId64 for the profile being queried.")]
        string steamId,
        CancellationToken cancellationToken) =>
        steamProfileService.GetProfileDataAvailabilityAsync(new SteamIdRequest(steamId), cancellationToken);

    [McpServerTool, Description("Searches the Steam store catalog using the official app list API and local filtering.")]
    public Task<SteamToolResponse> steam_search_store_apps(
        [Description("Search query matched against store app names.")]
        string query,
        [Description("Maximum number of matches to return. Defaults to 10 and is capped at 50.")]
        int? maxResults,
        [Description("Include DLC in search results. Defaults to false.")]
        bool? includeDlc,
        CancellationToken cancellationToken) =>
        steamProfileService.SearchStoreAppsAsync(
            new SearchStoreAppsRequest(
                query,
                maxResults ?? 10,
                includeDlc ?? false),
            cancellationToken);

    [McpServerTool, Description("Searches the Steam store using tag IDs through the website search endpoint.")]
    public Task<SteamToolResponse> steam_search_store_apps_by_tags(
        [Description("Steam tag IDs to require in the search.")]
        int[] tagIds,
        [Description("Optional text query to combine with the tag filter.")]
        string? query,
        [Description("Maximum number of matches to return. Defaults to 20 and is capped at 50.")]
        int? maxResults,
        [Description("Include DLC in search results. Defaults to false.")]
        bool? includeDlc,
        CancellationToken cancellationToken) =>
        steamProfileService.SearchStoreAppsByTagsAsync(
            new SearchStoreAppsByTagsRequest(
                tagIds,
                query,
                maxResults ?? 20,
                includeDlc ?? false),
            cancellationToken);

    [McpServerTool, Description("Fetches compact Steam store metadata for one or more appIds.")]
    public Task<SteamToolResponse> steam_get_store_app_metadata(
        [Description("Steam appIds to enrich. Keep the list small and targeted.")]
        int[] appIds,
        CancellationToken cancellationToken) =>
        steamProfileService.GetStoreAppMetadataAsync(new GetStoreAppMetadataRequest(appIds), cancellationToken);
}