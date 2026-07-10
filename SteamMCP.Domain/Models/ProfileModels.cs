using System.Text.Json.Serialization;

namespace SteamMCP.Domain;

public sealed record ResolvedProfileData(
    string OriginalInput,
    string NormalizedInput,
    string InputKind,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? VanityId = null);

public sealed record PlayerSummaryData(
    string PersonaName,
    string ProfileUrl,
    string VisibilityState,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? AvatarUrl = null);

public sealed record ProfileAvailabilityData(
    string Profile,
    string PlayerSummary,
    string OwnedGames,
    string RecentlyPlayedGames,
    string Inventory);