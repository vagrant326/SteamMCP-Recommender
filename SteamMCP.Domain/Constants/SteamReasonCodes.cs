namespace SteamMCP.Domain;

public static class SteamReasonCodes
{
    public const string AppNotFound = "app_not_found";
    public const string ProfilePrivate = "profile_private";
    public const string UserNotFound = "user_not_found";
    public const string OwnedGamesHidden = "owned_games_hidden";
    public const string RecentGamesHidden = "recent_games_hidden";
    public const string InventoryHidden = "inventory_hidden";
    public const string InsufficientData = "insufficient_data";
    public const string UpstreamBadRequest = "upstream_bad_request";
    public const string UpstreamNotFound = "upstream_not_found";
    public const string UpstreamError = "upstream_error";
    public const string RateLimited = "rate_limited";
    public const string UnsupportedTool = "unsupported_tool";
    public const string InvalidSteamId = "invalid_steam_id";
    public const string UnsupportedIdentifier = "unsupported_identifier";
}