using System.Net;
using Microsoft.Extensions.Logging;

namespace BuyKo.Ingestion.Fetching;

/// <summary>Downloads store pages politely. Abstracted so the crawler can be tested without the network.</summary>
public interface IPageFetcher
{
    /// <param name="minInterval">Pause between requests to the same host (see <see cref="Configuration.StoreConfig.GetRequestDelay"/>).</param>
    Task<FetchedPage> GetAsync(Uri url, TimeSpan minInterval, CancellationToken ct);
}

/// <param name="Html">Null for 404.</param>
public sealed record FetchedPage(Uri Url, HttpStatusCode StatusCode, string? Html)
{
    public bool IsNotFound => StatusCode == HttpStatusCode.NotFound;
}

/// <summary>Downloads files (product photos) with the same politeness as pages: throttle per host, retries, User-Agent.</summary>
public interface IFileFetcher
{
    /// <summary>The file, or null for 404. Larger than <paramref name="maxBytes"/> → <see cref="InvalidDataException"/>.</summary>
    Task<FetchedFile?> GetFileAsync(Uri url, TimeSpan minInterval, long maxBytes, CancellationToken ct);
}

/// <param name="ContentType">Media type from the response, e.g. "image/jpeg"; null when the server sent none.</param>
public sealed record FetchedFile(Uri Url, string? ContentType, byte[] Content);

/// <summary>
/// HTTP GET with the request throttle and a few retries for temporary failures (5xx, 408, 429, network errors).
/// Every attempt, retries included, waits its turn in <see cref="RequestThrottle"/>.
/// 401/403 end with <see cref="AccessDeniedException"/>, 404 is returned as a page without HTML.
/// </summary>
internal sealed class PageFetcher(HttpClient http, RequestThrottle throttle, TimeProvider time, ILogger<PageFetcher> logger)
    : IPageFetcher, IFileFetcher
{
    /// <summary>Honest bot name: the store can see who we are.</summary>
    public const string UserAgent = "Mozilla/5.0 (compatible; BuyKoBot/0.1; student price-comparison project)";

    internal const int MaxAttempts = 3;

    private static readonly TimeSpan MaxRetryAfter = TimeSpan.FromMinutes(1);

    public Task<FetchedPage> GetAsync(Uri url, TimeSpan minInterval, CancellationToken ct) =>
        SendAsync(
            url, minInterval,
            async response => new FetchedPage(url, response.StatusCode, await response.Content.ReadAsStringAsync(ct)),
            new FetchedPage(url, HttpStatusCode.NotFound, null),
            ct);

    public Task<FetchedFile?> GetFileAsync(Uri url, TimeSpan minInterval, long maxBytes, CancellationToken ct) =>
        SendAsync<FetchedFile?>(
            url, minInterval,
            async response =>
            {
                if (response.Content.Headers.ContentLength > maxBytes)
                {
                    throw new InvalidDataException($"{url} is {response.Content.Headers.ContentLength} bytes, more than {maxBytes}.");
                }

                var content = await response.Content.ReadAsByteArrayAsync(ct);
                return content.LongLength > maxBytes
                    ? throw new InvalidDataException($"{url} is {content.LongLength} bytes, more than {maxBytes}.")
                    : new FetchedFile(url, response.Content.Headers.ContentType?.MediaType, content);
            },
            null,
            ct);

    private async Task<T> SendAsync<T>(
        Uri url, TimeSpan minInterval, Func<HttpResponseMessage, Task<T>> read, T notFound, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            await throttle.WaitTurnAsync(url.Host, minInterval, ct);
            logger.LogDebug("GET {Url} (attempt {Attempt})", url, attempt);

            HttpResponseMessage response;
            try
            {
                // Buffers the whole body, so a connection lost mid-page also lands in the catch.
                response = await http.GetAsync(url, ct);
            }
            catch (Exception ex) when (attempt < MaxAttempts && IsTransient(ex, ct))
            {
                var delay = Backoff(attempt);
                logger.LogWarning("{Url} failed ({Error}); retry {Attempt} of {Max} in {Delay}.",
                    url, ex.Message, attempt, MaxAttempts - 1, delay);
                await Task.Delay(delay, time, ct);
                continue;
            }

            TimeSpan retryDelay;
            using (response)
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return notFound;
                }

                if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
                {
                    throw new AccessDeniedException(url, response.StatusCode, IsBotChallenge(response));
                }

                // Other client errors are answers too, not glitches: no retry.
                if (!IsTransient(response.StatusCode) || attempt == MaxAttempts)
                {
                    response.EnsureSuccessStatusCode();
                    return await read(response);
                }

                retryDelay = RetryAfter(response) ?? Backoff(attempt);
                logger.LogWarning("{Url} answered {Status}; retry {Attempt} of {Max} in {Delay}.",
                    url, (int)response.StatusCode, attempt, MaxAttempts - 1, retryDelay);
            }

            await Task.Delay(retryDelay, time, ct);
        }
    }

    private static bool IsBotChallenge(HttpResponseMessage response) =>
        response.Headers.TryGetValues("cf-mitigated", out var values)
        && values.Any(v => v.Equals("challenge", StringComparison.OrdinalIgnoreCase));

    private static bool IsTransient(HttpStatusCode status) =>
        (int)status >= 500 || status is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests;

    /// <summary>Network errors and timeouts (but not our own cancellation).</summary>
    private static bool IsTransient(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested);

    /// <summary>2 s, then 4 s.</summary>
    private static TimeSpan Backoff(int attempt) => TimeSpan.FromSeconds(2 * Math.Pow(2, attempt - 1));

    private TimeSpan? RetryAfter(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        var delay = header?.Delta ?? (header?.Date is { } date ? date - time.GetUtcNow() : null);
        return delay is { } d && d > TimeSpan.Zero ? (d < MaxRetryAfter ? d : MaxRetryAfter) : null;
    }
}
