using System.Text.RegularExpressions;

namespace SteamMCP.Domain;

public static class SteamInputParser
{
    private static readonly Regex SteamIdRegex = new("^\\d{17}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex CommunityProfileRegex = new("^https?://steamcommunity\\.com/profiles/(?<steamId>\\d{17})/?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex CommunityVanityRegex = new("^https?://steamcommunity\\.com/id/(?<vanity>[A-Za-z0-9_-]{2,64})/?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex VanityIdRegex = new("^[A-Za-z0-9_-]{2,64}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool IsSteamId64(string input) => SteamIdRegex.IsMatch(input.Trim());

    public static ParsedSteamProfileInput ParseProfileInput(string input)
    {
        var trimmedInput = input.Trim();

        if (SteamIdRegex.IsMatch(trimmedInput))
        {
            return new ParsedSteamProfileInput(trimmedInput, SteamProfileInputKind.SteamId64, SteamId: trimmedInput);
        }

        var communityProfileMatch = CommunityProfileRegex.Match(trimmedInput);
        if (communityProfileMatch.Success)
        {
            var steamId = communityProfileMatch.Groups["steamId"].Value;
            return new ParsedSteamProfileInput(trimmedInput, SteamProfileInputKind.CommunityProfileUrl, SteamId: steamId);
        }

        var vanityUrlMatch = CommunityVanityRegex.Match(trimmedInput);
        if (vanityUrlMatch.Success)
        {
            var vanityId = vanityUrlMatch.Groups["vanity"].Value;
            return new ParsedSteamProfileInput(trimmedInput, SteamProfileInputKind.CommunityVanityUrl, VanityId: vanityId);
        }

        if (VanityIdRegex.IsMatch(trimmedInput))
        {
            return new ParsedSteamProfileInput(trimmedInput, SteamProfileInputKind.VanityId, VanityId: trimmedInput);
        }

        return new ParsedSteamProfileInput(trimmedInput, SteamProfileInputKind.Unsupported);
    }
}