using System.Diagnostics;
using BuyKo.Data.Entities;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Crawling;
using BuyKo.Ingestion.Fetching;
using BuyKo.Ingestion.Images;
using BuyKo.Ingestion.Importing;
using BuyKo.Ingestion.Matching;
using BuyKo.Ingestion.Output;
using Microsoft.Extensions.Options;

namespace BuyKo.Ingestion.Worker;

/// <summary>
/// One run, then exit: for every store crawls its catalogs, writes the offers to the database (<see cref="StoreImporter"/>)
/// and prints them; then matches the new offers to products (<see cref="OfferMatchingRunner"/>) and gives a photo to
/// products that have none (<see cref="ProductImageRunner"/>).
/// With <c>Ingestion:DryRun</c> it only crawls and prints. Exit code 0 on success, also when a store refused access
/// (a warning: that is the store's answer); 1 on an error (the worker or an import failed); 2 when there is nothing to crawl.
/// </summary>
internal sealed class CatalogCrawlWorker(
    CatalogCrawler crawler,
    IServiceScopeFactory scopes,
    IOptions<IngestionOptions> options,
    IOptions<ProductImageOptions> imageOptions,
    IHostApplicationLifetime lifetime,
    ILogger<CatalogCrawlWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var settings = options.Value;
            var allStores = StoreConfigLoader.LoadDirectory(StoresDirectory(settings));
            if (settings.MatchOnly || settings.ImagesOnly)
            {
                Console.WriteLine(settings.ImagesOnly
                    ? "Лише фото товарів (Ingestion:ImagesOnly): магазини не обходимо, не зіставляємо."
                    : "Лише зіставлення (Ingestion:MatchOnly): магазини не обходимо.");
                if (DatabaseSetupError() is { } setupError)
                {
                    logger.LogError("{Error}", setupError);
                    Environment.ExitCode = 1;
                    return;
                }

                if (!settings.ImagesOnly)
                {
                    await MatchAsync(stoppingToken);
                }

                await ImagesAsync(allStores, settings, force: settings.ImagesOnly, stoppingToken);
                return;
            }

            var (stores, skipped) = StoreSelection.Select(allStores, settings.Store);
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

            Console.WriteLine(settings.DryRun
                ? "Режим перевірки (Ingestion:DryRun): лише вивід у консоль, база даних не змінюється."
                : "Пропозиції записуються в базу даних (ConnectionStrings:BuyKo), після всіх магазинів — зіставлення з товарами.");

            if (!settings.DryRun && DatabaseSetupError() is { } error)
            {
                logger.LogError("{Error}", error);
                Environment.ExitCode = 1;
                return;
            }

            foreach (var store in stores)
            {
                try
                {
                    if (settings.DryRun)
                    {
                        foreach (var catalog in store.Catalogs)
                        {
                            await CrawlCatalogAsync(store, catalog, settings.MaxPages, stoppingToken);
                        }
                    }
                    else
                    {
                        await ImportStoreAsync(store, settings.MaxPages, stoppingToken);
                    }
                }
                catch (AccessDeniedException ex)
                {
                    // The store's answer, not our failure: a warning, the exit code stays 0 and the other stores go on.
                    // The run is marked "blocked" in sync_runs, last_sync_at stays, so the store's offers stay on the site.
                    var message = ex.IsBotChallenge
                        ? $"{store.Name}: сайт не пускає бота (перевірка Cloudflare, {(int?)ex.StatusCode}). Магазин пропущено."
                        : $"{store.Name}: доступ заборонено ({(int?)ex.StatusCode}). Магазин пропущено.";
                    Console.WriteLine();
                    Console.WriteLine(message);
                    Console.WriteLine("Захист не обходимо: потрібен дозвіл магазину для BuyKoBot або інше джерело даних (фід, API).");
                    Warn(message);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // The run is already marked failed in sync_runs; go on with the next store.
                    Environment.ExitCode = 1;
                    logger.LogError(ex, "{Store}: import failed.", store.Id);
                }
            }

            if (!settings.DryRun)
            {
                await MatchAsync(stoppingToken);
                await ImagesAsync(allStores, settings, force: false, stoppingToken);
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

    /// <summary>
    /// A warning for whoever watches the run: on GitHub Actions a yellow annotation on the run page
    /// (<c>::warning::</c>), elsewhere a log warning.
    /// </summary>
    private void Warn(string message)
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
        {
            Console.WriteLine($"::warning title={(message.StartsWith("Фото", StringComparison.Ordinal) ? "Фото" : "Магазин пропущено")}::{message}");
        }
        else
        {
            logger.LogWarning("{Message}", message);
        }
    }

    /// <summary>Fails before any request when the database is not configured (e.g. no connection string), instead of per store.</summary>
    private string? DatabaseSetupError()
    {
        try
        {
            using var scope = scopes.CreateScope();
            scope.ServiceProvider.GetRequiredService<StoreImporter>();
            return null;
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }
    }

    private static async Task<StoreImportResult> ImportWithAsync(
        IServiceScopeFactory scopes, StoreConfig store, int maxPages, Action<CatalogConfig, CrawledPage> onPage, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<StoreImporter>().ImportAsync(store, maxPages, onPage, ct);
    }

    private async Task ImportStoreAsync(StoreConfig store, int maxPages, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        CatalogConfig? current = null;

        var result = await ImportWithAsync(scopes, store, maxPages, (catalog, page) =>
        {
            if (!ReferenceEquals(catalog, current))
            {
                current = catalog;
                PrintCatalogHeader(store, catalog, maxPages);
            }

            PrintPage(page);
        }, ct);

        Console.WriteLine();
        Console.WriteLine(
            $"{store.Name}: записано сторінок {result.Pages}, пропозицій {result.OffersSeen} " +
            $"(нових {result.Created}, змінилась ціна чи наявність {result.Changed}" +
            (result.WithoutPrice > 0 ? $", без ціни не збережено {result.WithoutPrice}" : "") +
            $") за {stopwatch.Elapsed:mm\\:ss}.");
        Console.WriteLine(result.Status == SyncRunStatus.Succeeded
            ? "Каталог прочитано повністю: «ціни оновлено» магазину пересунуто на цей імпорт."
            : "Прочитано не весь каталог (Ingestion:MaxPages): ціни оновлено, але «ціни оновлено» магазину не змінювалось.");
    }

    private async Task MatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var run = await scope.ServiceProvider.GetRequiredService<OfferMatchingRunner>().RunAsync(ct);
        var result = run.Matching;

        Console.WriteLine();
        Console.WriteLine(
            $"Зіставлення: чекало {result.Pending} пропозицій; додано до наявних товарів {result.Matched}, " +
            $"нових товарів {result.NewProducts.Count}; чекають далі: без фасування {result.NoPackSize}, без бренду {result.NoBrand}.");
        Console.WriteLine($"Каталог: злито дублікатів {run.Merged}, оновлено назв {run.Renamed}.");
    }

    /// <summary>
    /// Photos for products that have none, from the whole catalog. A failure here is a warning, not a failed run:
    /// prices are already saved, and the next run tries the photos again.
    /// </summary>
    /// <param name="force">Run even when <c>Ingestion:Images:Enabled</c> is off (an explicit --images-only).</param>
    private async Task ImagesAsync(IReadOnlyList<StoreConfig> stores, IngestionOptions settings, bool force, CancellationToken ct)
    {
        var images = imageOptions.Value;
        if (!images.Enabled && !force)
        {
            return;
        }

        Console.WriteLine();
        if (!images.HasFtp)
        {
            Console.WriteLine("Фото товарів пропущено: немає налаштувань FTP (Ingestion:Images:FtpHost, FtpUsername, FtpPassword).");
            return;
        }

        try
        {
            var stopwatch = Stopwatch.StartNew();
            await using var scope = scopes.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ProductImageRunner>().RunAsync(stores, settings.ImagesMax, ct);
            Console.WriteLine(
                $"Фото: товарів без фото, для яких є джерело, взято {result.Attempted}; завантажено {result.Saved}, " +
                $"не вдалося {result.Failed} (спробуємо наступного разу) за {stopwatch.Elapsed:mm\\:ss}.");
            foreach (var blocked in result.Blocked)
            {
                // Not a failure of the run: the store's bot protection (MasterZoo: Cloudflare) refuses our crawler,
                // from GitHub's data centres and from a home network alike. We don't get around it.
                Warn($"Фото з {blocked} не завантажено: магазин не віддає фото боту (захист від ботів). " +
                    "Товари, які є лише в цьому магазині й PetHouse, лишаються із заглушкою категорії.");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Product photos failed.");
            Warn($"Фото товарів не оновлено: {ex.Message}");
        }
    }

    private async Task CrawlCatalogAsync(StoreConfig store, CatalogConfig catalog, int maxPages, CancellationToken ct)
    {
        PrintCatalogHeader(store, catalog, maxPages);

        var stopwatch = Stopwatch.StartNew();
        int pageCount = 0, products = 0, offers = 0, inStock = 0;

        await foreach (var page in crawler.CrawlAsync(store, catalog, maxPages, ct))
        {
            pageCount++;
            products += page.ProductCount;
            offers += page.Offers.Count;
            inStock += page.Offers.Count(o => o.InStock);
            PrintPage(page);
        }

        Console.WriteLine();
        Console.WriteLine($"Разом: сторінок {pageCount}, товарів {products}, пропозицій {offers} (у наявності {inStock}) за {stopwatch.Elapsed:mm\\:ss}.");
    }

    private static void PrintCatalogHeader(StoreConfig store, CatalogConfig catalog, int maxPages)
    {
        Console.WriteLine();
        Console.WriteLine($"{store.Name} · {catalog.Name} · {catalog.Url}");
        var pages = maxPages > 0 ? $"сторінок: {maxPages}" : "увесь каталог";
        Console.WriteLine($"Не частіше одного запиту на {store.GetRequestDelay().TotalSeconds:0.#} с · {pages} (Ingestion:MaxPages)");
    }

    private static void PrintPage(CrawledPage page)
    {
        Console.WriteLine();
        Console.WriteLine($"— сторінка {page.Page}{(page.LastPage is { } last ? $"/{last}" : "")} · товарів: {page.ProductCount} · пропозицій: {page.Offers.Count} —");
        foreach (var offer in page.Offers)
        {
            Console.WriteLine(OfferLine.Format(offer));
        }
    }

    private static string StoresDirectory(IngestionOptions settings) =>
        Path.GetFullPath(settings.StoresPath, AppContext.BaseDirectory);
}
