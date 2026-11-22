using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Crawling;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using static BuyKo.Tests.Ingestion.IngestionTestData;

namespace BuyKo.Tests.Ingestion;

public sealed class CatalogCrawlerTests
{
    private const string Page1 = "https://shop.test/ua/cat/";
    private const string Page2 = "https://shop.test/ua/cat/page/2/";
    private const string Page3 = "https://shop.test/ua/cat/page/3/";

    [Fact]
    public async Task StopsAtTheLastPageThePageReports()
    {
        // 30 products, 24 per page: 2 pages. Page 3 exists but must not be requested.
        var fetcher = new FakePageFetcher(new()
        {
            [Page1] = Page(30, 24, Product(1, "A", Variant(1, "2 кг", "100")), Product(2, "B", Variant(2, "2 кг", "200"))),
            [Page2] = Page(30, 24, Product(3, "C", Variant(3, "2 кг", "300"))),
            [Page3] = Page(30, 24, Product(4, "D", Variant(4, "2 кг", "400"))),
        });

        var pages = await Crawl(fetcher, Store());

        Assert.Equal(new[] { Page1, Page2 }, fetcher.Requested);
        Assert.Equal(new[] { (1, 2), (2, 2) }, pages.Select(p => (p.Page, p.LastPage ?? 0)));
        Assert.Equal(new[] { "A", "B", "C" }, pages.SelectMany(p => p.Offers).Select(o => o.Name));
    }

    [Fact]
    public async Task WithoutTotals_StopsAtTheFirst404()
    {
        var fetcher = new FakePageFetcher(new()
        {
            [Page1] = Page(0, 0, Product(1, "A", Variant(1, "2 кг", "100"))),
            [Page2] = Page(0, 0, Product(2, "B", Variant(2, "2 кг", "200"))),
        });

        var pages = await Crawl(fetcher, Store(knowsLastPage: false));

        Assert.Equal(new[] { Page1, Page2, Page3 }, fetcher.Requested);
        Assert.Equal(2, pages.Count);
    }

    [Fact]
    public async Task StopsWhenThePageRepeatsSeenProducts()
    {
        // Some sites answer an out-of-range page with the last real page.
        var samePage = Page(0, 0, Product(1, "A", Variant(1, "2 кг", "100")));
        var fetcher = new FakePageFetcher(new() { [Page1] = samePage, [Page2] = samePage });

        var pages = await Crawl(fetcher, Store(knowsLastPage: false));

        Assert.Single(pages);
    }

    [Fact]
    public async Task StopsAtAPageWithoutProducts()
    {
        var fetcher = new FakePageFetcher(new()
        {
            [Page1] = Page(0, 0, Product(1, "A", Variant(1, "2 кг", "100"))),
            [Page2] = "<html><body>Технічні роботи</body></html>",
        });

        Assert.Single(await Crawl(fetcher, Store(knowsLastPage: false)));
    }

    [Theory]
    [InlineData(1, LogLevel.Warning)] // nothing at all: the layout may have changed
    [InlineData(2, LogLevel.Information)] // past the end of a catalog that does not tell its last page
    public async Task EmptyPage_IsAWarningOnlyWhenItIsTheFirst(int emptyPage, LogLevel expected)
    {
        var pages = new Dictionary<string, string> { [Page1] = Page(0, 0, Product(1, "A", Variant(1, "2 кг", "100"))) };
        pages[emptyPage == 1 ? Page1 : Page2] = "<html><body>Товарів не знайдено</body></html>";
        var logger = new RecordingLogger();

        var crawler = new CatalogCrawler(new FakePageFetcher(pages), logger);
        await foreach (var _ in crawler.CrawlAsync(Store(knowsLastPage: false), Store().Catalogs[0], 10, CancellationToken.None))
        {
        }

        var (level, message) = Assert.Single(logger.Entries);
        Assert.Equal(expected, level);
        Assert.Contains("no products", message);
    }

    [Fact]
    public async Task RespectsMaxPagesAndPassesTheStoreDelay()
    {
        var fetcher = new FakePageFetcher(new()
        {
            [Page1] = Page(100, 24, Product(1, "A", Variant(1, "2 кг", "100"))),
            [Page2] = Page(100, 24, Product(2, "B", Variant(2, "2 кг", "200"))),
        });
        var store = Store() with { RequestDelayMs = 1500 };

        await Crawl(fetcher, store, maxPages: 1);

        Assert.Equal(new[] { Page1 }, fetcher.Requested);
        Assert.Equal(TimeSpan.FromMilliseconds(1500), Assert.Single(fetcher.Intervals));
    }

    [Fact]
    public async Task MaxPagesZero_ReadsTheWholeCatalog()
    {
        var fetcher = new FakePageFetcher(new()
        {
            [Page1] = Page(0, 0, Product(1, "A", Variant(1, "2 кг", "100"))),
            [Page2] = Page(0, 0, Product(2, "B", Variant(2, "2 кг", "200"))),
            [Page3] = Page(0, 0, Product(3, "C", Variant(3, "2 кг", "300"))),
        });

        var pages = await Crawl(fetcher, Store(knowsLastPage: false), maxPages: 0);

        Assert.Equal(3, pages.Count);
    }

    [Fact]
    public void WithoutPagination_OnlyTheFirstPageIsKnown()
    {
        var store = Store() with { Pagination = null };

        Assert.Equal(new Uri(Page1), CatalogCrawler.PageUrl(store, store.Catalogs[0], 1));
        Assert.Null(CatalogCrawler.PageUrl(store, store.Catalogs[0], 2));
    }

    private static async Task<List<CrawledPage>> Crawl(FakePageFetcher fetcher, StoreConfig store, int maxPages = 10)
    {
        var crawler = new CatalogCrawler(fetcher, NullLogger<CatalogCrawler>.Instance);
        var pages = new List<CrawledPage>();
        await foreach (var page in crawler.CrawlAsync(store, store.Catalogs[0], maxPages, CancellationToken.None))
        {
            pages.Add(page);
        }

        return pages;
    }

    private sealed class RecordingLogger : ILogger<CatalogCrawler>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }
}
