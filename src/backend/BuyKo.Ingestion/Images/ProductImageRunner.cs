using BuyKo.Data.DbServices;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Fetching;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BuyKo.Ingestion.Images;

/// <summary>
/// The photo step of a worker run: every product still without a photo gets one, from the best store that has it
/// (<see cref="ProductImageOptions.SourceStores"/>), shrunk to WebP and uploaded to the site as
/// <c>/images/{categoryId}/{productId}.webp</c>. The whole catalog is checked on every run, whichever stores were crawled;
/// products that have a photo are never downloaded again, so re-runs are cheap. Each photo is saved at once, so a
/// stopped run keeps what it did; a product whose sources all failed waits for the next run. A store that refuses the
/// bot (403, e.g. a Cloudflare challenge for GitHub's data-centre IPs) is not asked again in the same run.
/// </summary>
public sealed class ProductImageRunner(
    IProductImageDbService db,
    IFileFetcher fetcher,
    IImageStore store,
    IOptions<ProductImageOptions> options,
    ILogger<ProductImageRunner> logger)
{
    /// <param name="stores">All store configs: which of them map photos, and how often their hosts may be asked.</param>
    public async Task<ProductImageResult> RunAsync(IReadOnlyCollection<StoreConfig> stores, int? maxProducts, CancellationToken ct)
    {
        var o = options.Value;
        var configs = stores.ToDictionary(s => s.Id, StringComparer.Ordinal);
        var usable = o.SourceStores
            .Where(id => configs.TryGetValue(id, out var config) && MapsImages(config))
            .ToList();
        var blocked = new List<string>();
        var limit = maxProducts ?? o.MaxPerRun;
        int attempted = 0, saved = 0, failed = 0, afterId = 0;

        // Page by page, so that once a store is blocked its products stop taking places in this run's batch:
        // the next page is asked only for products that a still usable store has a photo of.
        while (attempted < limit && usable.Count > 0)
        {
            var page = await db.GetProductsWithoutImageAsync(usable, afterId, Math.Min(PageSize, limit - attempted), ct);
            if (page.Count == 0)
            {
                break;
            }

            foreach (var product in page)
            {
                afterId = product.ProductId;
                if (attempted >= limit || !product.Sources.Any(s => usable.Contains(s.StoreCode)))
                {
                    continue;
                }

                attempted++;
                if (await SaveFirstAsync(product, usable, blocked, configs, o, ct) is { } photo)
                {
                    await db.SetImageAsync(product.ProductId, photo.Path, ct);
                    saved++;
                    logger.LogInformation("Фото {Number}: товар {Product} ← {Store}, {Size} КБ.",
                        saved, product.ProductId, photo.Store, (photo.Bytes + 512) / 1024);
                }
                else
                {
                    failed++;
                }
            }
        }

        return new ProductImageResult(attempted, saved, failed, blocked);
    }

    private const int PageSize = 100;

    /// <summary>The uploaded photo, or null when no source worked.</summary>
    /// <param name="usable">Stores still asked in this run; a store that refuses the bot leaves it for <paramref name="blocked"/>.</param>
    private async Task<(string Path, string Store, int Bytes)?> SaveFirstAsync(
        ProductImageCandidate product, List<string> usable, List<string> blocked, Dictionary<string, StoreConfig> configs,
        ProductImageOptions o, CancellationToken ct)
    {
        foreach (var source in Ordered(product.Sources, usable).ToList())
        {
            if (!usable.Contains(source.StoreCode))
            {
                continue; // blocked while trying an earlier source of this product
            }

            try
            {
                if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var url))
                {
                    continue;
                }

                // The store's own pause: photos and catalog pages of one host share the throttle.
                var file = await fetcher.GetFileAsync(url, configs[source.StoreCode].GetRequestDelay(), o.MaxDownloadBytes, ct);
                if (file is null)
                {
                    logger.LogInformation("Product {Product}: photo {Url} is gone (404).", product.ProductId, url);
                    continue;
                }

                if (file.ContentType is { } type && !type.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                {
                    logger.LogWarning("Product {Product}: {Url} is {Type}, not an image.", product.ProductId, url, type);
                    continue;
                }

                var webp = ProductImageResizer.ToWebp(file.Content, o.MaxSize, o.Quality);
                var relative = PathOf(product);
                await store.UploadAsync(relative, webp, ct);
                return ($"/images/{relative}", source.StoreCode, webp.Length);
            }
            catch (AccessDeniedException ex)
            {
                // The store's answer, not a glitch: the same for every photo of this host (Cloudflare lets home IPs
                // through and challenges data centres like GitHub's). Not bypassed; the other stores' photos are used.
                usable.Remove(source.StoreCode);
                blocked.Add(source.StoreCode);
                logger.LogWarning(
                    "{Store}: фото не віддає боту ({Status}{Challenge}); до кінця прогону беремо фото інших магазинів.",
                    source.StoreCode, (int?)ex.StatusCode, ex.IsBotChallenge ? ", перевірка Cloudflare" : "");
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogWarning("Product {Product}: photo from {Store} failed: {Error}", product.ProductId, source.StoreCode, ex.Message);
            }
        }

        return null;
    }

    /// <summary>"1/123.webp": the category folder keeps a few hundred files per folder instead of thousands in one.</summary>
    internal static string PathOf(ProductImageCandidate product) => $"{product.CategoryId}/{product.ProductId}.webp";

    /// <summary>Best store first, in-stock first within a store.</summary>
    internal static IEnumerable<ProductImageSource> Ordered(IEnumerable<ProductImageSource> found, List<string> sources) =>
        found
            .Where(s => sources.Contains(s.StoreCode))
            .OrderBy(s => sources.IndexOf(s.StoreCode))
            .ThenByDescending(s => s.InStock);

    private static bool MapsImages(StoreConfig config) =>
        config.Extraction.Product.Image is not null || config.Extraction.Variant.Image is not null;
}

/// <param name="Attempted">Products without a photo that a usable source store has one for (up to the per-run limit).</param>
/// <param name="Blocked">Stores that refused the bot in this run (their photos were skipped from then on).</param>
public sealed record ProductImageResult(int Attempted, int Saved, int Failed, IReadOnlyList<string> Blocked);
