namespace SteamMCP.Infrastructure.Steam;

public sealed class SteamOptions
{
    public const string DefaultBaseUrl = "https://api.steampowered.com/";

    public string? ApiKey { get; set; }
    public bool CacheEnabled { get; set; } = true;
    public int CacheTtlMinutes { get; set; } = 15;
    public string BaseUrl { get; set; } = DefaultBaseUrl;
}