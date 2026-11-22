using System.Net;

namespace BuyKo.Ingestion.Fetching;

/// <summary>
/// The store refused to serve the page (401 or 403). It is the store's answer, not a glitch: no retries, and the crawl
/// of this store stops. Getting around it (pretending to be a browser, solving a bot challenge) is not an option;
/// the way forward is the store's permission or another data source.
/// </summary>
public sealed class AccessDeniedException(Uri url, HttpStatusCode statusCode, bool isBotChallenge)
    : HttpRequestException(
        $"{url.Host} refused access to {url} ({(int)statusCode}{(isBotChallenge ? ", bot challenge" : "")}).",
        inner: null,
        statusCode)
{
    public Uri Url { get; } = url;

    /// <summary>The answer is a bot check page (Cloudflare marks it with <c>cf-mitigated: challenge</c>).</summary>
    public bool IsBotChallenge { get; } = isBotChallenge;
}
