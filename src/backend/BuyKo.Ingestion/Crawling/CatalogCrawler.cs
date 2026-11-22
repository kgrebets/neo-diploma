using System.Globalization;
using System.Runtime.CompilerServices;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Extraction;
using BuyKo.Ingestion.Fetching;
using Microsoft.Extensions.Logging;

namespace BuyKo.Ingestion.Crawling;

/// <param name="Page">1-based page number.</param>
/// <param name="LastPage">Null while the number of pages is unknown.</param>
public sealed record CrawledPage(int Page, int? LastPage, Uri Url, IReadOnlyList<ScrapedOffer> Offers, int ProductCount);

/// <summary>
/// Walks a catalog page by page and yields the offers of each page as soon as it is read.
/// Stops at the last page (when the page tells it), at a 404, at a page without products,
/// at a page that repeats already seen products, or at <c>maxPages</c>.
/// </summary>
public sealed class CatalogCrawler(IPageFetcher fetcher, ILogger<CatalogCrawler> logger)
{
    /// <param name="maxPages">
    /// Pages to read at most; 0 (or less) reads the whole catalog, still no more than
    /// <see cref="IngestionLimits.MaxPagesPerCatalog"/>.
    /// </param>
    public async IAsyncEnumerable<CrawledPage> CrawlAsync(
        StoreConfig store,
        CatalogConfig catalog,
        int maxPages,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var pageLimit = maxPages > 0 ? Math.Min(maxPages, IngestionLimits.MaxPagesPerCatalog) : IngestionLimits.MaxPagesPerCatalog;
        var seenProducts = new HashSet<string>(StringComparer.Ordinal);
        int? lastPage = null;

        for (var page = 1; page <= pageLimit && (lastPage is null || page <= lastPage); page++)
        {
            var url = PageUrl(store, catalog, page);
            if (url is null)
            {
                yield break;
            }

            var fetched = await fetcher.GetAsync(url, store.GetRequestDelay(), ct);
            if (fetched.IsNotFound || fetched.Html is null)
            {
                logger.LogInformation("{Url}: 404, the catalog ends here.", url);
                yield break;
            }

            var extracted = CatalogPageExtractor.Extract(fetched.Html, url, store);
            if (extracted.ProductCount == 0)
            {
                // Without a known last page, an empty page after the first one is simply past the end (РОСТ, /p/7/).
                if (page == 1)
                {
                    logger.LogWarning("{Url}: no products found. The page layout may have changed.", url);
                }
                else
                {
                    logger.LogInformation("{Url}: no products, the catalog ends here.", url);
                }

                yield break;
            }

            if (extracted.ProductIds.Count > 0 && extracted.ProductIds.All(seenProducts.Contains))
            {
                logger.LogInformation("{Url}: the same products as before, the catalog ends here.", url);
                yield break;
            }

            seenProducts.UnionWith(extracted.ProductIds);
            lastPage ??= extracted.LastPage;

            yield return new CrawledPage(page, lastPage, url, extracted.Offers, extracted.ProductCount);
        }
    }

    /// <summary>Page 1 is the catalog URL; the next ones follow <see cref="PaginationConfig.PageUrl"/>.</summary>
    internal static Uri? PageUrl(StoreConfig store, CatalogConfig catalog, int page)
    {
        if (page == 1)
        {
            return catalog.Url;
        }

        if (store.Pagination is null)
        {
            return null;
        }

        var url = store.Pagination.PageUrl
            .Replace("{catalogUrl}", catalog.Url.AbsoluteUri, StringComparison.Ordinal)
            .Replace("{page}", page.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        return new Uri(catalog.Url, url);
    }
}
