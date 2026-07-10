namespace SteamMCP.Application;

public sealed record ResolveProfileRequest(string ProfileInput);

public sealed record SteamIdRequest(string SteamId);

public sealed record GetOwnedGamesRequest(
    string SteamId,
    int Offset = 0,
    int MaxResults = 100);

public sealed record GetWishlistRequest(
    string SteamId,
    int Offset = 0,
    int MaxResults = 50);

public sealed record GetStoreAppMetadataRequest(IReadOnlyList<int> AppIds);

public sealed record SearchStoreAppsRequest(
    string Query,
    int MaxResults = 10,
    bool IncludeDlc = false);

public sealed record SearchStoreAppsByTagsRequest(
    IReadOnlyList<int> TagIds,
    string? Query = null,
    int MaxResults = 20,
    bool IncludeDlc = false);