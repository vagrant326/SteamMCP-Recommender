using SteamMCP.Domain;

namespace SteamMCP.Application;

public interface ISteamApiClient
{
    Task<SteamToolResponse> ResolveProfileAsync(ParsedSteamProfileInput input, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetPlayerSummaryAsync(string steamId, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetOwnedGamesAsync(GetOwnedGamesRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetWishlistAsync(GetWishlistRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetRecentlyPlayedGamesAsync(string steamId, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetProfileDataAvailabilityAsync(string steamId, CancellationToken cancellationToken);
    Task<SteamToolResponse> SearchStoreAppsAsync(SearchStoreAppsRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> SearchStoreAppsByTagsAsync(SearchStoreAppsByTagsRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetStoreAppMetadataAsync(GetStoreAppMetadataRequest request, CancellationToken cancellationToken);
}