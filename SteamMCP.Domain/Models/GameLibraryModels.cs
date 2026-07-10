using System.Text.Json.Serialization;

namespace SteamMCP.Domain;

public sealed record OwnedGamesData(
    int TotalCount,
    int Offset,
    int ReturnedCount,
    bool HasMore,
    IReadOnlyList<OwnedGameData> Games);

public sealed record OwnedGameData(
    int AppId,
    string Name,
    decimal HoursPlayed,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? LastPlayedOn = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? UserReview = null);

public sealed record WishlistData(
    int TotalCount,
    int Offset,
    int ReturnedCount,
    bool HasMore,
    IReadOnlyList<WishlistItemData> Items);

public sealed record WishlistItemData(
    int Rank,
    int AppId,
    string Name,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? AddedOn = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? Priority = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<int>? TagIds = null);

public sealed record RecentlyPlayedGamesData(IReadOnlyList<RecentlyPlayedGameData> Games);

public sealed record RecentlyPlayedGameData(
    int AppId,
    string Name,
    decimal HoursLastTwoWeeks,
    decimal HoursPlayed);