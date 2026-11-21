using System.Text;
using System.Text.Json;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Fetching;

namespace BuyKo.Tests.Ingestion;

/// <summary>Store config, pages and a fake fetcher shaped like PetHouse, without the network.</summary>
internal static class IngestionTestData
{
    public static readonly Uri CatalogUrl = new("https://shop.test/ua/cat/");

    /// <param name="knowsLastPage">Whether the config maps the total number of products and the page size.</param>
    public static StoreConfig Store(bool knowsLastPage = true) => new()
    {
        Id = "test-shop",
        Name = "Тест-Шоп",
        Website = new Uri("https://shop.test/"),
        Catalogs = [new CatalogConfig { Category = "cat-food", Name = "Сухий корм для котів", Url = CatalogUrl }],
        Pagination = new PaginationConfig
        {
            PageUrl = "{catalogUrl}page/{page}/",
            TotalItems = knowsLastPage ? "..catalog.attr.count" : null,
            PageSize = knowsLastPage ? "..catalog.attr.goods-for-page" : null,
        },
        Extraction = new ExtractionConfig
        {
            Source = ExtractionSources.NextFlight,
            Products = "..catalog.goods[*]",
            Product = new ProductFieldsConfig { Id = "id", Name = "title", Brand = "brand-name", Url = "url" },
            Variants = "prices[*]",
            Variant = new VariantFieldsConfig { Id = "id", PackSize = "name", Price = "price", OldPrice = "price-wd", OutOfStock = "not-avaliable" },
        },
    };

    /// <summary>
    /// A page the way Next.js streams it: a text row with a newline and Cyrillic (byte-length prefixed, no terminator),
    /// right after it the JSON row with the catalog, all split over two scripts.
    /// </summary>
    public static string Page(int totalCount, int pageSize, params object[] goods) => FlightPage(new
    {
        catalog = new Dictionary<string, object?>
        {
            ["attr"] = new Dictionary<string, object?> { ["count"] = totalCount, ["goods-for-page"] = pageSize },
            ["goods"] = goods,
        },
    });

    /// <summary>Any server props, wrapped into a React element row the way Next.js streams them.</summary>
    public static string FlightPage(object props)
    {
        const string text = "<p>Сухий корм\nдля котів</p>";
        var json = JsonSerializer.Serialize(new object?[] { "$", "$L1b", null, new { props } });
        var flight = $"1:\"$Sreact.fragment\"\n2:T{Encoding.UTF8.GetByteCount(text):x},{text}5:{json}\n";
        var middle = flight.Length / 2;

        return "<html><body><script>(self.__next_f=self.__next_f||[]).push([0])</script>"
            + Push(flight[..middle]) + Push(flight[middle..]) + "</body></html>";
    }

    public static Dictionary<string, object?> Product(int id, string title, params object[] variants) => new()
    {
        ["id"] = id,
        ["title"] = title,
        ["brand-name"] = "Royal Canin",
        ["url"] = $"/ua/cat/product-{id}/",
        ["prices"] = variants,
    };

    public static Dictionary<string, object?> Variant(int id, string pack, string price, string? oldPrice = null, bool available = true) => new()
    {
        ["id"] = id,
        ["name"] = pack,
        ["price"] = price,
        ["price-wd"] = oldPrice ?? price,
        ["not-avaliable"] = available ? "0" : "1",
    };

    private static string Push(string chunk) => $"<script>self.__next_f.push([1,{JsonSerializer.Serialize(chunk)}])</script>";
}

/// <summary>Serves pages from memory; anything else is a 404. Remembers what was requested.</summary>
internal sealed class FakePageFetcher(Dictionary<string, string> pages) : IPageFetcher
{
    public List<string> Requested { get; } = [];

    public List<TimeSpan> Intervals { get; } = [];

    public Task<FetchedPage> GetAsync(Uri url, TimeSpan minInterval, CancellationToken ct)
    {
        Requested.Add(url.AbsoluteUri);
        Intervals.Add(minInterval);
        return Task.FromResult(pages.TryGetValue(url.AbsoluteUri, out var html)
            ? new FetchedPage(url, System.Net.HttpStatusCode.OK, html)
            : new FetchedPage(url, System.Net.HttpStatusCode.NotFound, null));
    }
}
