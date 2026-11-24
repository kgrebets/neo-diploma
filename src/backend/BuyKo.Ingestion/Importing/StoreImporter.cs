using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Crawling;
using BuyKo.Ingestion.Extraction;

namespace BuyKo.Ingestion.Importing;

/// <summary>
/// One import of one store into the database: the store row, a <c>sync_runs</c> row, and every catalog page upserted into
/// <c>offers</c> as soon as it is read. All offers of the run get the run start as <c>last_seen_at</c>.
/// <list type="bullet">
/// <item>every catalog read to its end → <see cref="SyncRunStatus.Succeeded"/>, the store's <c>last_sync_at</c> moves;</item>
/// <item>stopped by the page limit → <see cref="SyncRunStatus.Partial"/>, <c>last_sync_at</c> stays (otherwise unread
///   offers would disappear from the site);</item>
/// <item>access refused → <see cref="SyncRunStatus.Blocked"/>; any other error, or a catalog without products →
///   <see cref="SyncRunStatus.Failed"/>. The exception goes on to the caller.</item>
/// </list>
/// </summary>
public sealed class StoreImporter(CatalogCrawler crawler, IOfferImportDbService db, TimeProvider time)
{
    /// <param name="onPage">Called after each page is saved, e.g. to print it.</param>
    public async Task<StoreImportResult> ImportAsync(
        StoreConfig store, int maxPages, Action<CatalogConfig, CrawledPage>? onPage, CancellationToken ct)
    {
        var storeRow = await db.UpsertStoreAsync(store.Id, store.Name, store.Website.AbsoluteUri, ct);
        var startedAt = time.GetUtcNow();
        var run = await db.StartRunAsync(storeRow.Id, startedAt, ct);
        var withoutPrice = 0;
        var complete = true;

        try
        {
            foreach (var catalog in store.Catalogs)
            {
                var categoryId = await db.FindCategoryIdAsync(catalog.Category, ct)
                    ?? throw new InvalidOperationException($"{store.Id}: category '{catalog.Category}' is not in the database.");

                int pages = 0;
                int? lastPage = null;
                await foreach (var page in crawler.CrawlAsync(store, catalog, maxPages, ct))
                {
                    pages++;
                    lastPage = page.LastPage;

                    var imports = page.Offers.Select(o => ToImport(o, store)).OfType<OfferImport>().ToList();
                    withoutPrice += page.Offers.Count - imports.Count;
                    var counts = await db.UpsertOffersAsync(storeRow.Id, categoryId, imports, startedAt, ct);

                    run.Pages++;
                    run.OffersSeen += imports.Count;
                    run.OffersCreated += counts.Created;
                    run.OffersChanged += counts.Changed;
                    onPage?.Invoke(catalog, page);
                }

                if (pages == 0)
                {
                    // Most likely the page layout changed. Succeeding here would hide every offer of the store.
                    throw new InvalidOperationException($"{store.Id}: no products found in '{catalog.Name}' ({catalog.Url}).");
                }

                complete &= !StoppedByPageLimit(pages, lastPage, maxPages);
            }

            var status = complete ? SyncRunStatus.Succeeded : SyncRunStatus.Partial;
            await db.FinishRunAsync(run, status, time.GetUtcNow(), ct: ct);
            return new StoreImportResult(status, run.Pages, run.OffersSeen, run.OffersCreated, run.OffersChanged, withoutPrice);
        }
        catch (Exception ex)
        {
            var status = ex is Fetching.AccessDeniedException ? SyncRunStatus.Blocked : SyncRunStatus.Failed;
            var error = ex is OperationCanceledException ? "Stopped before the end." : ex.Message;
            await db.FinishRunAsync(run, status, time.GetUtcNow(), error, CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// The store's item as an offer row, or null without a price (it cannot take part in comparison)
    /// or without anything to identify it by.
    /// </summary>
    internal static OfferImport? ToImport(ScrapedOffer offer, StoreConfig store)
    {
        var externalId = offer.VariantId ?? offer.ProductId ?? offer.Url?.AbsoluteUri;
        if (offer.Price is not { } price || externalId is null)
        {
            return null;
        }

        return new OfferImport(
            ExternalId: externalId,
            ExternalProductId: offer.ProductId,
            Title: offer.Name,
            Brand: offer.Brand,
            Url: (offer.Url ?? store.Website).AbsoluteUri,
            PackSizeText: offer.PackSizeText,
            PackSizeValue: offer.PackSize?.Value,
            PackSizeUnit: offer.PackSize?.Unit,
            Price: price,
            OldPrice: offer.OldPrice,
            InStock: offer.InStock,
            ImageUrl: offer.ImageUrl?.AbsoluteUri);
    }

    /// <summary>The crawler hit the page limit while the catalog may have more pages.</summary>
    private static bool StoppedByPageLimit(int pages, int? lastPage, int maxPages)
    {
        var limit = maxPages > 0 ? Math.Min(maxPages, IngestionLimits.MaxPagesPerCatalog) : IngestionLimits.MaxPagesPerCatalog;
        return pages >= limit && (lastPage is null || lastPage > pages);
    }
}

/// <param name="WithoutPrice">Offers on the pages that were not saved because they had no recognizable price.</param>
public sealed record StoreImportResult(SyncRunStatus Status, int Pages, int OffersSeen, int Created, int Changed, int WithoutPrice);
