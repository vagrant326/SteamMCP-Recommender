using Microsoft.Extensions.Options;
using SteamMCP.Application;
using SteamMCP.Domain;

namespace SteamMCP.Infrastructure.Steam;

internal sealed class SteamWebApiClient : ISteamApiClient
{
    private readonly SteamProfileClient _profileClient;
    private readonly SteamStoreClient _storeClient;

    public SteamWebApiClient(HttpClient httpClient, IOptions<SteamOptions> steamOptions)
    {
        var transport = new SteamTransport(httpClient, steamOptions.Value);
        _profileClient = new SteamProfileClient(transport);
        _storeClient = new SteamStoreClient(transport);
    }

    public Task<SteamToolResponse> ResolveProfileAsync(ParsedSteamProfileInput input, CancellationToken cancellationToken) =>
        _profileClient.ResolveProfileAsync(input, cancellationToken);

    public Task<SteamToolResponse> GetPlayerSummaryAsync(string steamId, CancellationToken cancellationToken) =>
        _profileClient.GetPlayerSummaryAsync(steamId, cancellationToken);

    public Task<SteamToolResponse> GetOwnedGamesAsync(GetOwnedGamesRequest request, CancellationToken cancellationToken) =>
        _profileClient.GetOwnedGamesAsync(request, cancellationToken);

    public Task<SteamToolResponse> GetWishlistAsync(GetWishlistRequest request, CancellationToken cancellationToken) =>
        _profileClient.GetWishlistAsync(request, cancellationToken);

    public Task<SteamToolResponse> GetRecentlyPlayedGamesAsync(string steamId, CancellationToken cancellationToken) =>
        _profileClient.GetRecentlyPlayedGamesAsync(steamId, cancellationToken);

    public Task<SteamToolResponse> GetProfileDataAvailabilityAsync(string steamId, CancellationToken cancellationToken) =>
        _profileClient.GetProfileDataAvailabilityAsync(steamId, cancellationToken);

    public Task<SteamToolResponse> SearchStoreAppsAsync(SearchStoreAppsRequest request, CancellationToken cancellationToken) =>
        _storeClient.SearchStoreAppsAsync(request, cancellationToken);

    public Task<SteamToolResponse> SearchStoreAppsByTagsAsync(SearchStoreAppsByTagsRequest request, CancellationToken cancellationToken) =>
        _storeClient.SearchStoreAppsByTagsAsync(request, cancellationToken);

    public Task<SteamToolResponse> GetStoreAppMetadataAsync(GetStoreAppMetadataRequest request, CancellationToken cancellationToken) =>
        _storeClient.GetStoreAppMetadataAsync(request, cancellationToken);
}