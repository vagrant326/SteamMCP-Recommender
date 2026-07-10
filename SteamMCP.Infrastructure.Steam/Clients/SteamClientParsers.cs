using System.Text.RegularExpressions;
using System.Web;
using HtmlAgilityPack;
using SteamMCP.Domain;

namespace SteamMCP.Infrastructure.Steam;

internal static class SteamClientParsers
{
    private static readonly Regex AppIdFromLogoRegex = new("/apps/(?<appId>\\d+)/", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex CommunityReviewAppIdRegex = new("/recommended/(?<appId>\\d+)/", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex StorePageTagsBlockRegex = new(
        "<div\\s+class=\"glance_tags\\s+popular_tags\"[^>]*>(?<content>.*?)</div>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex StorePageTagLinkRegex = new(
        "<a[^>]*class=\"app_tag\"[^>]*href=\"(?<href>[^\"]+)\"[^>]*>(?<text>.*?)</a>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    public static StoreAppMetadataItemData ToStoreAppMetadata(StoreAppDetailsDto app, IReadOnlyList<StoreTagData>? tags) =>
        new(
            app.SteamAppId,
            app.Name,
            string.Equals(app.Type, "game", StringComparison.OrdinalIgnoreCase) ? null : app.Type,
            app.IsFree,
            string.IsNullOrWhiteSpace(app.ShortDescription) ? null : app.ShortDescription,
            string.IsNullOrWhiteSpace(app.ControllerSupport) ? null : app.ControllerSupport,
            ToDistinctDescriptions(app.Genres),
            ToDistinctDescriptions(app.Categories),
            ToDistinctValues(app.Developers),
            ToDistinctValues(app.Publishers),
            tags);

    public static IReadOnlyList<string>? ToDistinctDescriptions(IReadOnlyList<StoreDescriptorDto>? descriptors)
    {
        var values = descriptors?
            .Select(descriptor => descriptor.Description?.Trim())
            .Where(description => !string.IsNullOrWhiteSpace(description))
            .Select(description => description!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return values is { Length: > 0 } ? values : null;
    }

    public static IReadOnlyList<string>? ToDistinctValues(IReadOnlyList<string>? values)
    {
        var normalizedValues = values?
            .Select(value => value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return normalizedValues is { Length: > 0 } ? normalizedValues : null;
    }

    public static IReadOnlyList<int>? ToDistinctPositiveIntegers(IReadOnlyList<int>? values, int maxCount)
    {
        var normalizedValues = values?
            .Where(value => value > 0)
            .Distinct()
            .Take(maxCount)
            .ToArray();

        return normalizedValues is { Length: > 0 } ? normalizedValues : null;
    }

    public static IReadOnlyList<StoreTagData> ParseVisibleStoreTags(string html, IReadOnlyDictionary<string, int> tagDictionary)
    {
        var blockMatch = StorePageTagsBlockRegex.Match(html);
        if (!blockMatch.Success)
        {
            return [];
        }

        var tags = StorePageTagLinkRegex.Matches(blockMatch.Groups["content"].Value)
            .Select(match => HttpUtility.HtmlDecode(match.Groups["text"].Value).Trim())
            .Where(tagName => !string.IsNullOrWhiteSpace(tagName))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(tagName => new StoreTagData(
                tagName,
                tagDictionary.TryGetValue(tagName, out var tagId) ? tagId : null))
            .ToArray();

        return tags;
    }

    public static IReadOnlyDictionary<int, string> ParsePublicReviewSentiments(string html)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);

        var reviewNodes = document.DocumentNode.SelectNodes("//div[contains(concat(' ', normalize-space(@class), ' '), ' review_box ')]");
        if (reviewNodes is null || reviewNodes.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        var sentiments = new Dictionary<int, string>();

        foreach (var reviewNode in reviewNodes)
        {
            var reviewLink = reviewNode.SelectSingleNode(".//a[contains(@href, '/recommended/')]");
            var thumbsUpNode = reviewNode.SelectSingleNode(".//img[contains(@src, 'icon_thumbsUp')]");
            var thumbsDownNode = reviewNode.SelectSingleNode(".//img[contains(@src, 'icon_thumbsDown')]");

            var href = reviewLink?.GetAttributeValue("href", string.Empty);

            if (string.IsNullOrWhiteSpace(href))
            {
                continue;
            }

            var appIdMatch = CommunityReviewAppIdRegex.Match(href);
            if (!appIdMatch.Success || !int.TryParse(appIdMatch.Groups["appId"].Value, out var appId))
            {
                continue;
            }

            var reviewSentiment = thumbsDownNode is not null
                ? "negative"
                : thumbsUpNode is not null
                    ? "positive"
                    : null;

            if (reviewSentiment is null)
            {
                continue;
            }

            sentiments.TryAdd(appId, reviewSentiment);
        }

        return sentiments;
    }

    public static int? TryExtractAppIdFromLogo(string? logo)
    {
        if (string.IsNullOrWhiteSpace(logo))
        {
            return null;
        }

        var match = AppIdFromLogoRegex.Match(logo);
        return match.Success && int.TryParse(match.Groups["appId"].Value, out var appId)
            ? appId
            : null;
    }

    public static string? ToCompactUtcDate(long? unixTimeSeconds)
    {
        if (!unixTimeSeconds.HasValue || unixTimeSeconds.Value <= 0)
        {
            return null;
        }

        return DateTimeOffset.FromUnixTimeSeconds(unixTimeSeconds.Value)
            .UtcDateTime
            .ToString("yyyy-MM-dd");
    }

    public static decimal ToRoundedHours(int minutes) =>
        Math.Round(minutes / 60m, 1, MidpointRounding.AwayFromZero);

    public static string MapVisibilityState(int communityVisibilityState) =>
        communityVisibilityState >= 3 ? "public" : "limited_or_private";
}