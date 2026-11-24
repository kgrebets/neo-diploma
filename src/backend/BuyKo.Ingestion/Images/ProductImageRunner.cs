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
/// stopped run keeps what it did; a product whose sources all failed waits for the next run.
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
        var sources = o.SourceStores
            .Where(id => configs.TryGetValue(id, out var config) && MapsImages(config))
            .ToList();
        if (sources.Count == 0)
        {
            return new ProductImageResult(0, 0, 0);
        }

        var candidates = await db.GetProductsWithoutImageAsync(sources, maxProducts ?? o.MaxPerRun, ct);
        int saved = 0, failed = 0;

        foreach (var product in candidates)
        {
            if (await SaveFirstAsync(product, sources, configs, o, ct) is { } path)
            {
                await db.SetImageAsync(product.ProductId, path, ct);
                saved++;
            }
            else
            {
                failed++;
            }
        }

        return new ProductImageResult(candidates.Count, saved, failed);
    }

    /// <summary>The site path of the uploaded photo, or null when no source worked.</summary>
    private async Task<string?> SaveFirstAsync(
        ProductImageCandidate product, List<string> sources, Dictionary<string, StoreConfig> configs,
        ProductImageOptions o, CancellationToken ct)
    {
        foreach (var source in Ordered(product.Sources, sources))
        {
            try
            {
                if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var url))
                {
                    continue;
                }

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
                return $"/images/{relative}";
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

/// <param name="Candidates">Products without a photo that some source store has one for (up to the per-run limit).</param>
public sealed record ProductImageResult(int Candidates, int Saved, int Failed);
