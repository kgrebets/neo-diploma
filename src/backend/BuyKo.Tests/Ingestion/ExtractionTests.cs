using System.Text.Json.Nodes;
using BuyKo.Data.Entities;
using BuyKo.Ingestion.Extraction;
using BuyKo.Ingestion.Parsing;
using static BuyKo.Tests.Ingestion.IngestionTestData;

namespace BuyKo.Tests.Ingestion;

public sealed class ExtractionTests
{
    [Fact]
    public void NextFlightDecoder_ReadsJsonRowThatFollowsTextRowAcrossScripts()
    {
        var html = Page(1, 24, Product(7, "Royal Canin Indoor 27", Variant(1, "2 кг", "905,25")));

        var rows = NextFlightDecoder.Decode(html);

        var title = rows.SelectMany(r => JsonSelector.Select(r, "..catalog.goods[0].title")).Single();
        Assert.Equal("Royal Canin Indoor 27", title.GetValue<string>());
    }

    [Fact]
    public void NextFlightDecoder_PageWithoutFlightData_GivesNothing()
    {
        Assert.Empty(NextFlightDecoder.Decode("<html><body><h1>Каталог</h1></body></html>"));
    }

    [Fact]
    public void JsonScriptDecoder_ReadsTheScriptWithTheGivenId()
    {
        const string html = """
            <html><head><script type="application/ld+json">{"@type":"BreadcrumbList"}</script></head>
            <body><script id="xRequestId" type="application/json">"a1"</script>
            <script type="application/json" id="serverApp-state">
              {"CATALOG_PRODUCTS_SSR":{"total":2,"items":[{"title":"Корм <сухий>"}]}}
            </script></body></html>
            """;

        var root = Assert.Single(JsonScriptDecoder.Decode(html, "serverApp-state"));

        Assert.Equal("Корм <сухий>", JsonSelector.Text(root, "CATALOG_PRODUCTS_SSR.items[0].title"));
    }

    [Fact]
    public void JsonScriptDecoder_ReadsEveryLinkedDataBlockAndSkipsBrokenOnes()
    {
        const string html = """
            <script type="application/ld+json">{"@type":"WebSite","name":"Rost"}</script>
            <script type="application/ld+json">{"@type": broken</script>
            <script type="text/javascript">var x = {"@type":"Product"};</script>
            <script type="application/ld+json">
              [{"@type":"Product","name":"Корм 4кг"},{"@type":"Product","name":"Корм 2кг"}]
            </script>
            """;

        var roots = JsonScriptDecoder.DecodeLinkedData(html);

        Assert.Equal(2, roots.Count);
        Assert.Equal(new[] { "Корм 4кг", "Корм 2кг" },
            roots.SelectMany(r => JsonSelector.Select(r, "[?@type=Product]")).Select(p => JsonSelector.Text(p, "name")));
    }

    [Theory]
    [InlineData("<html><body><script id=\"other\" type=\"application/json\">{}</script></body></html>")]
    [InlineData("<html><body><script id=\"ng-state\" type=\"application/json\">{&q;broken</script></body></html>")]
    public void JsonScriptDecoder_MissingOrBrokenScript_GivesNothing(string html)
    {
        Assert.Empty(JsonScriptDecoder.Decode(html, "ng-state"));
    }

    [Theory]
    [InlineData("..catalog.goods[*].title", "A,B")]
    [InlineData("$..catalog.goods[1].title", "B")]
    [InlineData("data.catalog.attr.goods-for-page", "24")]
    [InlineData("..title", "A,B,Каталог")]
    [InlineData("data.missing", "")]
    [InlineData("attrs[?slug=packing].value", "400 г")]
    [InlineData("attrs[?slug=colour].value", "")]
    [InlineData("stock[?type=in_stock].name", "В наявності")]
    [InlineData("stock[?type=out_of_stock].name", "")]
    public void JsonSelector_SelectsBySubsetOfJsonPath(string path, string expected)
    {
        var json = JsonNode.Parse("""
            { "data": { "catalog": { "attr": { "goods-for-page": 24 }, "goods": [ { "title": "A" }, { "title": "B" } ] } },
              "meta": { "title": "Каталог" },
              "attrs": [ { "slug": "taste", "value": "курка" }, { "slug": "packing", "value": "400 г" } ],
              "stock": { "type": "in_stock", "name": "В наявності" } }
            """);

        var values = JsonSelector.Select(json, path).Select(n => n.ToString());

        Assert.Equal(expected, string.Join(",", values));
    }

    [Theory]
    [InlineData("goods[x]")]
    [InlineData("goods[")]
    [InlineData("a..")]
    [InlineData("")]
    [InlineData("attrs[?=packing]")]
    [InlineData("attrs[?slug=]")]
    [InlineData("attrs[slug=packing]")]
    public void JsonSelector_RejectsInvalidPaths(string path)
    {
        Assert.False(JsonSelector.TryParse(path, out _));
    }

    [Fact]
    public void Extractor_TurnsEveryPackSizeIntoAnOffer()
    {
        var html = Page(30, 24,
            Product(330, "Royal Canin Indoor 27",
                Variant(3928, "400 грамів", "199,75", oldPrice: "235,00"),
                Variant(3623, "4 кг", "2050,00", available: false)),
            Product(331, "Optimeal Kittens", Variant(5001, "200 + 200 грамм", "149,00")));

        var page = CatalogPageExtractor.Extract(html, new Uri(CatalogUrl, "page/2/"), Store());

        Assert.Equal(2, page.ProductCount);
        Assert.Equal(new[] { "330", "331" }, page.ProductIds);
        Assert.Equal(2, page.LastPage);
        Assert.Equal(3, page.Offers.Count);

        var small = page.Offers[0];
        Assert.Equal(("test-shop", "Тест-Шоп", "330", "3928"), (small.StoreId, small.StoreName, small.ProductId, small.VariantId));
        Assert.Equal(("Royal Canin Indoor 27", "Royal Canin"), (small.Name, small.Brand));
        Assert.Equal("https://shop.test/ua/cat/product-330/", small.Url?.AbsoluteUri);
        Assert.Equal(new PackSize(400, PackUnit.G), small.PackSize);
        Assert.Equal((199.75m, 235m, true), (small.Price, small.OldPrice, small.InStock));

        var outOfStock = page.Offers[1];
        Assert.Equal((2050m, (decimal?)null, false), (outOfStock.Price, outOfStock.OldPrice, outOfStock.InStock));

        Assert.Equal(new PackSize(400, PackUnit.G), page.Offers[2].PackSize);
    }

    [Fact]
    public void Extractor_SkipsProductsWithoutNameAndRepeatedProducts()
    {
        var html = Page(3, 24,
            Product(1, "  ", Variant(1, "2 кг", "100")),
            Product(2, "Josera  JosiCat", Variant(2, "10 кг", "1500")),
            Product(2, "Josera JosiCat", Variant(2, "10 кг", "1500")));

        var page = CatalogPageExtractor.Extract(html, CatalogUrl, Store());

        var offer = Assert.Single(page.Offers);
        Assert.Equal("Josera JosiCat", offer.Name);
    }

    [Fact]
    public void Extractor_ProductWithoutPackSizes_IsListedAsOutOfStock()
    {
        // PetHouse keeps sold-out products in the catalog with "prices": [].
        var html = Page(1, 24, Product(6753, "Brit Care Cat Daisy"));

        var offer = Assert.Single(CatalogPageExtractor.Extract(html, CatalogUrl, Store()).Offers);

        Assert.Equal(("Brit Care Cat Daisy", "6753", false), (offer.Name, offer.ProductId, offer.InStock));
        Assert.Equal(((PackSize?)null, (decimal?)null), (offer.PackSize, offer.Price));
    }

    [Fact]
    public void Extractor_WithoutTotalsInConfig_DoesNotKnowTheLastPage()
    {
        var html = Page(30, 24, Product(1, "Brit Care", Variant(1, "2 кг", "700")));

        Assert.Null(CatalogPageExtractor.Extract(html, CatalogUrl, Store(knowsLastPage: false)).LastPage);
    }

    [Fact]
    public void Extractor_UnrecognizedPackOrPrice_KeepsTheOfferWithRawData()
    {
        var html = Page(1, 24, Product(1, "Purina Cat Chow", Variant(1, "12 x 85 г", "ціна за запитом")));

        var offer = Assert.Single(CatalogPageExtractor.Extract(html, CatalogUrl, Store()).Offers);

        Assert.Equal(("12 x 85 г", (PackSize?)null, (decimal?)null), (offer.PackSizeText, offer.PackSize, offer.Price));
    }
}
