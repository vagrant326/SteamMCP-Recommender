using SteamMCP.Domain;

namespace SteamMCP.Application;

public interface ISteamProfileService
{
    Task<SteamToolResponse> ResolveProfileAsync(ResolveProfileRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetPlayerSummaryAsync(SteamIdRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetOwnedGamesAsync(GetOwnedGamesRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetWishlistAsync(GetWishlistRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetRecentlyPlayedGamesAsync(SteamIdRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetProfileDataAvailabilityAsync(SteamIdRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> SearchStoreAppsAsync(SearchStoreAppsRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> SearchStoreAppsByTagsAsync(SearchStoreAppsByTagsRequest request, CancellationToken cancellationToken);
    Task<SteamToolResponse> GetStoreAppMetadataAsync(GetStoreAppMetadataRequest request, CancellationToken cancellationToken);
}