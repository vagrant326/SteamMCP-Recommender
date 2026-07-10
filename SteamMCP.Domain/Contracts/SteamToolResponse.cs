using System.Text.Json.Serialization;

namespace SteamMCP.Domain;

public sealed record SteamToolResponse(
    string Status,
    string SteamId,
    string ToolType,
    string Summary,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    object? Data = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ReasonCode = null);

public static class SteamToolResponses
{
    public static SteamToolResponse Ok(string steamId, string toolType, object data, string summary) =>
        new("ok", steamId, toolType, summary, data, null);

    public static SteamToolResponse Blocked(string steamId, string toolType, string reasonCode, string summary) =>
        new("blocked", steamId, toolType, summary, null, reasonCode);
}