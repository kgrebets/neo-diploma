using BuyKo.Data.Database;
using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Ingestion.Crawling;
using BuyKo.Ingestion.Importing;
using BuyKo.Ingestion.Matching;
using BuyKo.Tests.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using static BuyKo.Tests.Ingestion.IngestionTestData;

namespace BuyKo.Tests.Ingestion;

/// <summary>The worker's database path: crawl → offers and sync_runs → matching → what the catalog shows.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class StoreImporterTests(DatabaseFixture database)
{
    private const string Page1 = "https://shop.test/ua/cat/";
    private const string Page2 = "https://shop.test/ua/cat/page/2/";
    private static readonly DateTimeOffset Start = new(2026, 11, 22, 6, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task WholeCatalog_IsSavedAsOffersWaitingForMatching_AndMovesLastSync()
    {
        var db = database.Seed();

        var result = await Importer(Catalog(), db).ImportAsync(Store(), maxPages: 0, onPage: null, CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal((2, 3, 3, 0, 1), (result.Pages, result.OffersSeen, result.Created, result.Changed, result.WithoutPrice));

        await using var check = database.NewContext();
        var store = await check.Stores.SingleAsync(s => s.Code == "test-shop");
        Assert.Equal(("Тест-Шоп", Start), (store.Name, store.LastSyncAt));

        var offers = await check.Offers.Where(o => o.StoreId == store.Id).OrderBy(o => o.ExternalId).ToListAsync();
        Assert.Equal(new[] { "11", "12", "21" }, offers.Select(o => o.ExternalId));
        Assert.All(offers, o => Assert.Equal((MatchStatus.Pending, Start, Start, 1), (o.MatchStatus, o.FirstSeenAt, o.LastSeenAt, o.CategoryId)));
        Assert.Equal(
            ("Royal Canin Indoor 27", "Royal Canin", "1", 689m, (decimal?)720m, true, (decimal?)2m, (PackUnit?)PackUnit.Kg),
            (offers[1].Title, offers[1].Brand, offers[1].ExternalProductId, offers[1].Price, offers[1].OldPrice, offers[1].InStock,
                offers[1].PackSizeValue, offers[1].PackSizeUnit));
        Assert.False(offers[2].InStock);

        var run = await check.SyncRuns.SingleAsync();
        Assert.Equal((SyncRunStatus.Succeeded, 2, 3, 3, 0, Start), (run.Status, run.Pages, run.OffersSeen, run.OffersCreated, run.OffersChanged, run.StartedAt));
        Assert.NotNull(run.FinishedAt);
    }

    [Fact]
    public async Task NextImport_UpdatesKnownOffers_AndCountsChanges()
    {
        var db = database.Seed();
        await Importer(Catalog(indoorPrice: "689"), db).ImportAsync(Store(), 0, null, CancellationToken.None);

        var next = Start.AddDays(1);
        var result = await Importer(Catalog(indoorPrice: "649"), db, next).ImportAsync(Store(), 0, null, CancellationToken.None);

        Assert.Equal((0, 1), (result.Created, result.Changed));
        await using var check = database.NewContext();
        var indoor = await check.Offers.SingleAsync(o => o.ExternalId == "12");
        Assert.Equal((649m, Start, next), (indoor.Price, indoor.FirstSeenAt, indoor.LastSeenAt));
        Assert.Equal(next, (await check.Stores.SingleAsync(s => s.Code == "test-shop")).LastSyncAt);
    }

    [Fact]
    public async Task PageLimit_IsPartial_AndKeepsLastSync()
    {
        var db = database.Seed();

        var result = await Importer(Catalog(), db).ImportAsync(Store(), maxPages: 1, onPage: null, CancellationToken.None);

        Assert.Equal((SyncRunStatus.Partial, 3), (result.Status, result.OffersSeen));
        await using var check = database.NewContext();
        Assert.Null((await check.Stores.SingleAsync(s => s.Code == "test-shop")).LastSyncAt);
        Assert.Equal(SyncRunStatus.Partial, (await check.SyncRuns.SingleAsync()).Status);
    }

    [Fact]
    public async Task CatalogWithoutProducts_FailsTheRun()
    {
        // Succeeding here would move last_sync_at and hide every offer of the store.
        var db = database.Seed();
        var fetcher = new FakePageFetcher(new() { [Page1] = "<html><body>Технічні роботи</body></html>" });

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Importer(fetcher, db).ImportAsync(Store(), 0, null, CancellationToken.None));

        Assert.Contains("no products", error.Message);
        await using var check = database.NewContext();
        var run = await check.SyncRuns.SingleAsync();
        Assert.Equal(SyncRunStatus.Failed, run.Status);
        Assert.Contains("no products", run.Error);
        Assert.Null((await check.Stores.SingleAsync(s => s.Code == "test-shop")).LastSyncAt);
    }

    [Fact]
    public async Task PageTheDatabaseRejects_FailsTheRun_InsteadOfLeavingItRunning()
    {
        // A misread price over numeric(10,2): the failed save must not take the run's own status down with it.
        var db = database.Seed();
        var fetcher = new FakePageFetcher(new()
        {
            [Page1] = Page(1, 1, Product(1, "Royal Canin Indoor 27", Variant(11, "2 кг", "33490075315294"))),
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => Importer(fetcher, db).ImportAsync(Store(), 0, null, CancellationToken.None));

        await using var check = database.NewContext();
        var run = await check.SyncRuns.SingleAsync();
        Assert.Equal(SyncRunStatus.Failed, run.Status);
        Assert.NotNull(run.FinishedAt);
        Assert.Empty(await check.Offers.ToListAsync());
    }

    [Fact]
    public async Task MatchedOffer_WithAnotherPackSize_GoesBackToMatching()
    {
        var db = database.Seed(TestData.Product(1, offers: [TestData.Offer(storeId: 1, price: 100)]));
        var import = new OfferImport("p1", null, "Product 1", null, "https://store-1.example/product", "2 кг", 2m, PackUnit.Kg, 100, null, true);

        await new OfferImportDbService(db).UpsertOffersAsync(1, 1, [import], Start);

        await using var check = database.NewContext();
        var offer = await check.Offers.SingleAsync();
        Assert.Equal(((int?)null, MatchStatus.Pending), (offer.ProductId, offer.MatchStatus));
    }

    [Fact]
    public async Task ImportedAndMatchedOffers_ShowUpInTheCatalog_UntilTheyLeaveTheStore()
    {
        var db = database.Seed();
        await Importer(Catalog(), db).ImportAsync(Store(), 0, null, CancellationToken.None);

        var matching = await new OfferMatchingRunner(new MatchingDbService(db), new FakeTimeProvider(Start)).RunAsync(CancellationToken.None);

        Assert.Equal((3, 0, 3), (matching.Matching.Pending, matching.Matching.Matched, matching.Matching.NewProducts.Count));
        var catalog = await new ProductDbService(database.NewContext())
            .SearchAsync(new ProductSearchCriteria(Text: "royal", CategorySlug: "cat-food", Skip: 0, Take: 10));
        Assert.Equal(
            new[] { "Royal Canin Indoor 27, 400 г", "Royal Canin Indoor 27, 2 кг", "Royal Canin Kitten, 2 кг" },
            catalog.Items.Select(p => p.Name));
        Assert.All(catalog.Items, p => Assert.Equal("Тест-Шоп", Assert.Single(p.Offers).Store.Name));

        // Next full import: the kitten food is gone from the store, so its offer is no longer current.
        var gone = new FakePageFetcher(new()
        {
            [Page1] = Page(1, 2, Product(1, "Royal Canin Indoor 27", Variant(11, "400 г", "199"), Variant(12, "2 кг", "689", "720"))),
        });
        await Importer(gone, database.NewContext(), Start.AddDays(1)).ImportAsync(Store(), 0, null, CancellationToken.None);

        var kitten = (await new ProductDbService(database.NewContext())
            .SearchAsync(new ProductSearchCriteria("kitten", null, 0, 10))).Items.Single();
        Assert.Empty(kitten.Offers);
    }

    /// <summary>Two pages: Indoor 27 in two pack sizes, Kitten out of stock, and Fit 32 without a readable price.</summary>
    private static FakePageFetcher Catalog(string indoorPrice = "689") => new(new()
    {
        [Page1] = Page(3, 2,
            Product(1, "Royal Canin Indoor 27", Variant(11, "400 г", "199"), Variant(12, "2 кг", indoorPrice, "720")),
            Product(2, "Royal Canin Kitten", Variant(21, "2 кг", "900", available: false))),
        [Page2] = Page(3, 2, Product(3, "Royal Canin Fit 32", Variant(31, "2 кг", "ціну уточнюйте"))),
    });

    private static StoreImporter Importer(FakePageFetcher fetcher, BuyKoDbContext db, DateTimeOffset? now = null) =>
        new(new CatalogCrawler(fetcher, NullLogger<CatalogCrawler>.Instance), new OfferImportDbService(db), new FakeTimeProvider(now ?? Start));
}
