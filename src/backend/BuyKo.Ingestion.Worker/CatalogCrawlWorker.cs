using System.Diagnostics;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Crawling;
using BuyKo.Ingestion.Fetching;
using BuyKo.Ingestion.Output;
using Microsoft.Extensions.Options;

namespace BuyKo.Ingestion.Worker;

/// <summary>
/// One run: loads the store configs, crawls every catalog and prints each offer to the console, then exits.
/// Exit code 0 on success, 1 on an error or when a store refused access, 2 when there is nothing to crawl.
/// </summary>
internal sealed class CatalogCrawlWorker(
    CatalogCrawler crawler,
    IOptions<IngestionOptions> options,
    IHostApplicationLifetime lifetime,
    ILogger<CatalogCrawlWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var settings = options.Value;
            var (stores, skipped) = StoreSelection.Select(StoreConfigLoader.LoadDirectory(StoresDirectory(settings)), settings.Store);
            foreach (var store in skipped)
            {
                Console.WriteLine($"{store.Name}: вимкнено в stores/{store.Id}.json (\"enabled\": false), пропускаю. Явний запуск: --store {store.Id}");
            }

            if (stores.Count == 0)
            {
                logger.LogError("No enabled store config matches '{Store}' in {Path}.", settings.Store, StoresDirectory(settings));
                Environment.ExitCode = 2;
                return;
            }

            foreach (var store in stores)
            {
                try
                {
                    foreach (var catalog in store.Catalogs)
                    {
                        await CrawlCatalogAsync(store, catalog, settings.MaxPages, stoppingToken);
                    }
                }
                catch (AccessDeniedException ex)
                {
                    // One store saying "no" does not stop the others.
                    Environment.ExitCode = 1;
                    Console.WriteLine();
                    Console.WriteLine(ex.IsBotChallenge
                        ? $"{store.Name}: сайт не пускає бота (перевірка Cloudflare, {(int?)ex.StatusCode}). Магазин пропущено."
                        : $"{store.Name}: доступ заборонено ({(int?)ex.StatusCode}). Магазин пропущено.");
                    Console.WriteLine("Захист не обходимо: потрібен дозвіл магазину для BuyKoBot або інше джерело даних (фід, API).");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            Console.WriteLine("Зупинено.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Crawl failed.");
            Environment.ExitCode = 1;
        }
        finally
        {
            lifetime.StopApplication();
        }
    }

    private async Task CrawlCatalogAsync(StoreConfig store, CatalogConfig catalog, int maxPages, CancellationToken ct)
    {
        Console.WriteLine();
        Console.WriteLine($"{store.Name} · {catalog.Name} · {catalog.Url}");
        var pages = maxPages > 0 ? $"сторінок: {maxPages}" : "увесь каталог";
        Console.WriteLine($"Не частіше одного запиту на {store.GetRequestDelay().TotalSeconds:0.#} с · {pages} (Ingestion:MaxPages)");

        var stopwatch = Stopwatch.StartNew();
        int pageCount = 0, products = 0, offers = 0, inStock = 0;

        await foreach (var page in crawler.CrawlAsync(store, catalog, maxPages, ct))
        {
            pageCount++;
            products += page.ProductCount;
            offers += page.Offers.Count;
            inStock += page.Offers.Count(o => o.InStock);

            Console.WriteLine();
            Console.WriteLine($"— сторінка {page.Page}{(page.LastPage is { } last ? $"/{last}" : "")} · товарів: {page.ProductCount} · пропозицій: {page.Offers.Count} —");
            foreach (var offer in page.Offers)
            {
                Console.WriteLine(OfferLine.Format(offer));
            }
        }

        Console.WriteLine();
        Console.WriteLine($"Разом: сторінок {pageCount}, товарів {products}, пропозицій {offers} (у наявності {inStock}) за {stopwatch.Elapsed:mm\\:ss}.");
    }

    private static string StoresDirectory(IngestionOptions settings) =>
        Path.GetFullPath(settings.StoresPath, AppContext.BaseDirectory);
}
