using BuyKo.Data.DbServices;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Fetching;
using BuyKo.Ingestion.Images;
using BuyKo.Ingestion.Importing;
using BuyKo.Ingestion.Extraction;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace BuyKo.Tests.Ingestion;

/// <summary>The photo step without network, FTP or database: which photo is taken, what is uploaded, what is saved.</summary>
public sealed class ProductImageTests
{
    private static readonly string[] Sources = ["masterzoo", "zoolandia", "rost"];

    [Fact]
    public async Task Photo_FromTheBestStore_IsShrunkToWebp_UploadedByCategory_AndSaved()
    {
        var db = new FakeImageDb(Candidate(1935, 1,
            Source("rost", "https://rost.test/a.jpg"),
            Source("masterzoo", "https://mz.test/a.jpg")));
        var fetcher = new FakeFileFetcher { ["https://mz.test/a.jpg"] = Png(1200, 800) };
        var store = new FakeImageStore();

        var result = await Runner(db, fetcher, store).RunAsync(Stores(), null, CancellationToken.None);

        Assert.Equal((1, 1, 0), (result.Attempted, result.Saved, result.Failed));
        Assert.Equal(new[] { "https://mz.test/a.jpg" }, fetcher.Requested); // MasterZoo is listed before РОСТ
        var (path, content) = Assert.Single(store.Uploaded);
        Assert.Equal("1/1935.webp", path);
        Assert.Equal(("/images/1/1935.webp"), db.Saved[1935]);

        using var webp = SKCodec.Create(new MemoryStream(content));
        Assert.Equal(SKEncodedImageFormat.Webp, webp.EncodedFormat);
        Assert.Equal((600, 400), (webp.Info.Width, webp.Info.Height)); // fits 600×600, keeps 3:2
    }

    [Fact]
    public async Task SmallPhoto_IsNotEnlarged()
    {
        var db = new FakeImageDb(Candidate(1, 1, Source("zoolandia", "https://zl.test/x355.jpg")));
        var store = new FakeImageStore();

        await Runner(db, new FakeFileFetcher { ["https://zl.test/x355.jpg"] = Png(355, 355) }, store)
            .RunAsync(Stores(), null, CancellationToken.None);

        using var webp = SKCodec.Create(new MemoryStream(store.Uploaded.Single().Content));
        Assert.Equal((355, 355), (webp.Info.Width, webp.Info.Height));
    }

    [Fact]
    public async Task FailingSource_FallsBackToTheNextStore_AndAProductWithoutAnyWorkingSourceWaits()
    {
        var db = new FakeImageDb(
            Candidate(1, 1, Source("masterzoo", "https://mz.test/gone.jpg"), Source("rost", "https://rost.test/ok.jpg")),
            Candidate(2, 1, Source("masterzoo", "https://mz.test/not-an-image.jpg")));
        var fetcher = new FakeFileFetcher
        {
            ["https://rost.test/ok.jpg"] = Png(10, 10),
            ["https://mz.test/not-an-image.jpg"] = "<html>…</html>"u8.ToArray(),
        };

        var result = await Runner(db, fetcher, new FakeImageStore()).RunAsync(Stores(), null, CancellationToken.None);

        Assert.Equal((2, 1, 1), (result.Attempted, result.Saved, result.Failed));
        Assert.Equal("/images/1/1.webp", db.Saved[1]);
        Assert.False(db.Saved.ContainsKey(2)); // stays without a photo, the next run tries again
    }

    [Fact]
    public async Task StoreThatRefusesTheBot_IsNotAskedAgain_ItsProductsTakeOtherPhotos_OrLeaveRoomInTheBatch()
    {
        // Seen on GitHub Actions: assets.masterzoo.ua answers 403 with a Cloudflare challenge to data-centre IPs.
        var db = new FakeImageDb(
            Candidate(1, 1, Source("masterzoo", "https://mz.test/1.jpg"), Source("zoolandia", "https://zl.test/1.jpg")),
            Candidate(2, 1, Source("masterzoo", "https://mz.test/2.jpg")),
            Candidate(3, 1, Source("masterzoo", "https://mz.test/3.jpg"), Source("rost", "https://rost.test/3.jpg")),
            Candidate(4, 1, Source("rost", "https://rost.test/4.jpg")));
        var fetcher = new FakeFileFetcher
        {
            ["https://zl.test/1.jpg"] = Png(10, 10),
            ["https://rost.test/3.jpg"] = Png(10, 10),
            ["https://rost.test/4.jpg"] = Png(10, 10),
        };
        fetcher.RefusingHosts.Add("mz.test");

        var result = await Runner(db, fetcher, new FakeImageStore()).RunAsync(Stores(), maxProducts: 3, CancellationToken.None);

        Assert.Equal(new[] { "masterzoo" }, result.Blocked);
        Assert.Equal(1, fetcher.Requested.Count(url => url.StartsWith("https://mz.test/", StringComparison.Ordinal)));
        // Product 2 has only MasterZoo photos: it does not take a place, so product 4 still fits into the batch of 3.
        Assert.Equal((3, 3, 0), (result.Attempted, result.Saved, result.Failed));
        Assert.Equal(new[] { 1, 3, 4 }, db.Saved.Keys.Order());
    }

    [Fact]
    public async Task OnlyStoresThatMapPhotos_AreAsked_InTheConfiguredOrder_WithinTheRunLimit()
    {
        var db = new FakeImageDb();

        await Runner(db, new FakeFileFetcher(), new FakeImageStore(), maxPerRun: 300)
            .RunAsync([.. Stores(), Store("pethouse", image: null)], maxProducts: 20, CancellationToken.None);

        Assert.Equal(new[] { "masterzoo", "zoolandia", "rost" }, db.AskedStores);
        Assert.Equal(20, db.AskedLimit);
    }

    [Fact]
    public void InStockOffer_WinsWithinTheSameStore()
    {
        var ordered = ProductImageRunner.Ordered(
            [Source("rost", "r", inStock: true), Source("masterzoo", "a", inStock: false), Source("masterzoo", "b", inStock: true),
                Source("pethouse", "p", inStock: true)],
            [.. Sources]);

        Assert.Equal(new[] { "b", "a", "r" }, ordered.Select(s => s.Url));
    }

    [Fact]
    public void StorePhoto_GoesIntoTheOfferRow_AsAnAbsoluteLink()
    {
        var scraped = new ScrapedOffer("rost", "РОСТ", "1", null, "Optimeal", null, new Uri("https://rost.test/p.html"),
            "4кг", null, 1836m, null, true, new Uri("https://rost.test/media/1.jpg"));

        var import = StoreImporter.ToImport(scraped, Store("rost", image: "image"));

        Assert.Equal("https://rost.test/media/1.jpg", import?.ImageUrl);
    }

    private static ProductImageRunner Runner(
        FakeImageDb db, FakeFileFetcher fetcher, FakeImageStore store, int maxPerRun = 300) =>
        new(db, fetcher, store,
            Options.Create(new ProductImageOptions { SourceStores = [.. Sources], MaxPerRun = maxPerRun }),
            NullLogger<ProductImageRunner>.Instance);

    private static List<StoreConfig> Stores() =>
        [Store("masterzoo", "images[0]"), Store("zoolandia", "img@src"), Store("rost", "image")];

    private static StoreConfig Store(string id, string? image) => new()
    {
        Id = id,
        Name = id,
        Website = new Uri($"https://{id}.test/"),
        Catalogs = [],
        Extraction = new ExtractionConfig
        {
            Source = ExtractionSources.JsonLd,
            Products = "[*]",
            Product = new ProductFieldsConfig { Image = image },
            Variant = new VariantFieldsConfig { Price = "price" },
        },
    };

    private static ProductImageCandidate Candidate(int productId, int categoryId, params ProductImageSource[] sources) =>
        new(productId, categoryId, sources);

    private static ProductImageSource Source(string store, string url, bool inStock = true) => new(store, url, inStock);

    private static byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.SeaGreen);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private sealed class FakeImageDb(params ProductImageCandidate[] candidates) : IProductImageDbService
    {
        public Dictionary<int, string> Saved { get; } = [];

        /// <summary>What the first page was asked for.</summary>
        public string[]? AskedStores { get; private set; }

        public int? AskedLimit { get; private set; }

        /// <summary>Like the real query: products after the id that one of the stores has a photo of.</summary>
        public Task<List<ProductImageCandidate>> GetProductsWithoutImageAsync(
            IReadOnlyCollection<string> storeCodes, int afterId, int limit, CancellationToken ct = default)
        {
            AskedStores ??= storeCodes.ToArray();
            AskedLimit ??= limit;
            return Task.FromResult(candidates
                .Where(c => c.ProductId > afterId && !Saved.ContainsKey(c.ProductId) && c.Sources.Any(s => storeCodes.Contains(s.StoreCode)))
                .OrderBy(c => c.ProductId)
                .Take(limit)
                .ToList());
        }

        public Task SetImageAsync(int productId, string imageUrl, CancellationToken ct = default)
        {
            Saved[productId] = imageUrl;
            return Task.CompletedTask;
        }
    }

    /// <summary>Known URLs answer with their bytes (content type from the first bytes), anything else is a 404.</summary>
    private sealed class FakeFileFetcher : Dictionary<string, byte[]>, IFileFetcher
    {
        public List<string> Requested { get; } = [];

        /// <summary>Hosts that answer 403 with a bot challenge.</summary>
        public HashSet<string> RefusingHosts { get; } = [];

        public Task<FetchedFile?> GetFileAsync(Uri url, TimeSpan minInterval, long maxBytes, CancellationToken ct)
        {
            Requested.Add(url.AbsoluteUri);
            if (RefusingHosts.Contains(url.Host))
            {
                throw new AccessDeniedException(url, System.Net.HttpStatusCode.Forbidden, isBotChallenge: true);
            }

            return Task.FromResult(TryGetValue(url.AbsoluteUri, out var content)
                ? new FetchedFile(url, content[0] == (byte)'<' ? "text/html" : "image/png", content)
                : null);
        }
    }

    private sealed class FakeImageStore : IImageStore
    {
        public List<(string Path, byte[] Content)> Uploaded { get; } = [];

        public Task UploadAsync(string path, byte[] content, CancellationToken ct)
        {
            Uploaded.Add((path, content));
            return Task.CompletedTask;
        }
    }
}
