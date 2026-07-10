using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using SteamMCP.Domain;

namespace SteamMCP.Infrastructure.Steam;

internal sealed class SteamTransport(HttpClient httpClient, SteamOptions options)
{
    private const int StoreRequestMinDelayMilliseconds = 750;
    private const int MaxStoreRateLimitRetries = 2;
    private const int DefaultStoreRateLimitRetryDelayMilliseconds = 5_000;
    private const string SteamStoreAgeGateCookie = "birthtime=-3599; lastagecheckage=1-January-1970; wants_mature_content=1";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly SemaphoreSlim _storeRequestThrottleLock = new(1, 1);
    private DateTimeOffset _lastStoreRequestAt = DateTimeOffset.MinValue;

    public SteamOptions Options => options;

    public async Task<(TResponse? Payload, SteamToolResponse? ErrorResponse)> TryGetPayloadAsync<TResponse>(
        string steamId,
        string toolType,
        string path,
        IReadOnlyDictionary<string, string?> queryParameters,
        CancellationToken cancellationToken)
    {
        if (!HasApiKey())
        {
            return (default, MissingApiKeyResponse(steamId, toolType));
        }

        var requestUri = BuildRequestUri(path, queryParameters);
        using var response = await httpClient.GetAsync(requestUri, cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return (
                default,
                SteamToolResponses.Blocked(
                    steamId,
                    toolType,
                    SteamReasonCodes.InsufficientData,
                    "Steam API request was unauthorized. Check STEAM_API_KEY."));
        }

        if (!response.IsSuccessStatusCode)
        {
            return (default, CreateUpstreamHttpErrorResponse(steamId, toolType, response.StatusCode, "Steam API"));
        }

        var payload = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
        if (payload is null)
        {
            return (
                default,
                SteamToolResponses.Blocked(
                    steamId,
                    toolType,
                    SteamReasonCodes.InsufficientData,
                    "Steam API returned an empty payload."));
        }

        return (payload, null);
    }

    public async Task<(TResponse? Payload, SteamToolResponse? ErrorResponse)> TryGetAbsolutePayloadAsync<TResponse>(
        string subject,
        string toolType,
        string absoluteUri,
        CancellationToken cancellationToken)
    {
        using var response = await SendThrottledStoreRequestAsync(absoluteUri, null, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return (default, CreateUpstreamHttpErrorResponse(subject, toolType, response.StatusCode, "Steam store"));
        }

        var payload = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
        if (payload is null)
        {
            return (
                default,
                SteamToolResponses.Blocked(
                    subject,
                    toolType,
                    SteamReasonCodes.InsufficientData,
                    "Steam store returned an empty payload."));
        }

        return (payload, null);
    }

    public async Task<(string? Content, SteamToolResponse? ErrorResponse)> TryGetAbsoluteTextAsync(
        string subject,
        string toolType,
        string absoluteUri,
        CancellationToken cancellationToken)
    {
        using var response = await SendThrottledStoreRequestAsync(absoluteUri, null, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return (null, CreateUpstreamHttpErrorResponse(subject, toolType, response.StatusCode, "Steam store"));
        }

        return (await response.Content.ReadAsStringAsync(cancellationToken), null);
    }

    public async Task<(string? Content, SteamToolResponse? ErrorResponse)> TryGetStorePageTextAsync(
        string subject,
        string toolType,
        string absoluteUri,
        CancellationToken cancellationToken)
    {
        using var response = await SendThrottledStoreRequestAsync(absoluteUri, SteamStoreAgeGateCookie, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return (null, CreateUpstreamHttpErrorResponse(subject, toolType, response.StatusCode, "Steam store"));
        }

        return (await response.Content.ReadAsStringAsync(cancellationToken), null);
    }

    public bool HasApiKey() => !string.IsNullOrWhiteSpace(options.ApiKey);

    public static string BuildRequestUri(string path, IReadOnlyDictionary<string, string?> queryParameters)
    {
        var builder = new StringBuilder(path);
        var firstParameter = true;

        foreach (var (key, value) in queryParameters)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            builder.Append(firstParameter ? '?' : '&');
            builder.Append(Uri.EscapeDataString(key));
            builder.Append('=');
            builder.Append(Uri.EscapeDataString(value));
            firstParameter = false;
        }

        return builder.ToString();
    }

    private async Task<HttpResponseMessage> SendThrottledStoreRequestAsync(
        string absoluteUri,
        string? cookieHeader,
        CancellationToken cancellationToken)
    {
        await _storeRequestThrottleLock.WaitAsync(cancellationToken);
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                var elapsed = DateTimeOffset.UtcNow - _lastStoreRequestAt;
                var remainingDelay = TimeSpan.FromMilliseconds(StoreRequestMinDelayMilliseconds) - elapsed;
                if (remainingDelay > TimeSpan.Zero)
                {
                    await Task.Delay(remainingDelay, cancellationToken);
                }

                using var request = new HttpRequestMessage(HttpMethod.Get, absoluteUri);
                if (!string.IsNullOrWhiteSpace(cookieHeader))
                {
                    request.Headers.TryAddWithoutValidation("Cookie", cookieHeader);
                }

                var response = await httpClient.SendAsync(request, cancellationToken);
                _lastStoreRequestAt = DateTimeOffset.UtcNow;

                if (response.StatusCode != HttpStatusCode.TooManyRequests || attempt >= MaxStoreRateLimitRetries)
                {
                    return response;
                }

                var retryDelay = response.Headers.RetryAfter?.Delta
                    ?? TimeSpan.FromMilliseconds(DefaultStoreRateLimitRetryDelayMilliseconds);

                response.Dispose();
                await Task.Delay(retryDelay, cancellationToken);
            }
        }
        finally
        {
            _storeRequestThrottleLock.Release();
        }
    }

    private static SteamToolResponse MissingApiKeyResponse(string steamId, string toolType) =>
        SteamToolResponses.Blocked(
            steamId,
            toolType,
            SteamReasonCodes.InsufficientData,
            "STEAM_API_KEY is not configured.");

    private static SteamToolResponse CreateUpstreamHttpErrorResponse(
        string subject,
        string toolType,
        HttpStatusCode statusCode,
        string serviceLabel)
    {
        var (reasonCode, summary) = ClassifyUpstreamHttpError(statusCode, serviceLabel);
        return SteamToolResponses.Blocked(subject, toolType, reasonCode, summary);
    }

    private static (string ReasonCode, string Summary) ClassifyUpstreamHttpError(HttpStatusCode statusCode, string serviceLabel) =>
        statusCode switch
        {
            HttpStatusCode.BadRequest => (
                SteamReasonCodes.UpstreamBadRequest,
                $"{serviceLabel} request was rejected as invalid (HTTP 400)."),
            HttpStatusCode.NotFound => (
                SteamReasonCodes.UpstreamNotFound,
                $"{serviceLabel} endpoint or resource was not found (HTTP 404)."),
            HttpStatusCode.TooManyRequests => (
                SteamReasonCodes.RateLimited,
                $"{serviceLabel} request was rate limited (HTTP 429)."),
            >= HttpStatusCode.InternalServerError => (
                SteamReasonCodes.UpstreamError,
                $"{serviceLabel} failed upstream with HTTP {(int)statusCode}."),
            _ => (
                SteamReasonCodes.InsufficientData,
                $"{serviceLabel} request failed with HTTP {(int)statusCode}.")
        };
}