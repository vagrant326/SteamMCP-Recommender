namespace SteamMCP.Domain;

public enum SteamProfileInputKind
{
    Unsupported,
    SteamId64,
    CommunityProfileUrl,
    CommunityVanityUrl,
    VanityId
}

public sealed record ParsedSteamProfileInput(
    string OriginalInput,
    SteamProfileInputKind Kind,
    string? SteamId = null,
    string? VanityId = null)
{
    public bool IsSupported => Kind != SteamProfileInputKind.Unsupported;
}