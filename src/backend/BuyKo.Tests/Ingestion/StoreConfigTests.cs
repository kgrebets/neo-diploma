using BuyKo.Ingestion.Configuration;

namespace BuyKo.Tests.Ingestion;

public sealed class StoreConfigTests
{
    private const string Valid = """
        {
          // comments and trailing commas are allowed
          "id": "test-shop",
          "name": "Тест-Шоп",
          "website": "https://shop.test/",
          "requestDelayMs": 1000,
          "catalogs": [ { "category": "cat-food", "name": "Корм", "url": "https://shop.test/cat/" } ],
          "pagination": { "pageUrl": "{catalogUrl}page/{page}/" },
          "extraction": {
            "source": "nextFlight",
            "products": "..catalog.goods[*]",
            "product": { "name": "title" },
            "variant": { "price": "price" },
          },
        }
        """;

    [Fact]
    public void ShippedStoreConfigsAreValid()
    {
        // Copied from BuyKo.Ingestion.Worker/stores by BuyKo.Tests.csproj.
        var stores = StoreConfigLoader.LoadDirectory(Path.Combine(AppContext.BaseDirectory, "stores"));

        Assert.Equal(new[] { "masterzoo", "pethouse" }, stores.Select(s => s.Id));
        Assert.All(stores, s => Assert.True(s.GetRequestDelay() >= IngestionLimits.MinRequestDelay));
        Assert.All(stores, s => Assert.Equal("cat-food", Assert.Single(s.Catalogs).Category));
    }

    [Fact]
    public void MinimalConfigLoadsWithDefaults()
    {
        var store = StoreConfigLoader.Parse(Valid, "test.json");

        Assert.Equal(TimeSpan.FromSeconds(1), store.GetRequestDelay());
        Assert.Null(store.Extraction.Variants);
    }

    [Theory]
    [InlineData("\"requestDelayMs\": 1000", "\"requestDelayMs\": 500", "requestDelayMs")]
    [InlineData("\"requestDelayMs\": 1000", "\"requestDelay\": 1000", "requestDelay")]
    [InlineData("\"id\": \"test-shop\"", "\"id\": \"Test Shop\"", "'id'")]
    [InlineData("{page}/", "2/", "{page}")]
    [InlineData("\"..catalog.goods[*]\"", "\"..catalog.goods[x]\"", "extraction.products")]
    [InlineData("\"nextFlight\"", "\"jsonLd\"", "jsonLd")]
    [InlineData("\"product\": { \"name\": \"title\" },", "", "product")]
    [InlineData("\"product\": { \"name\": \"title\" }", "\"product\": { }", "'extraction.product.name' or 'extraction.variant.name'")]
    [InlineData("\"variant\": { \"price\": \"price\" }", "\"variant\": { \"price\": \"price\", \"inStockValues\": [\"in_stock\"] }", "inStockValues")]
    [InlineData("\"variant\": { \"price\": \"price\" }", "\"variant\": { \"price\": \"price\", \"packSize\": \"attrs[slug=packing]\" }", "extraction.variant.packSize")]
    public void BrokenConfigFailsWithAClearMessage(string find, string replace, string expectedInMessage)
    {
        var json = Valid.Replace(find, replace, StringComparison.Ordinal);

        var error = Assert.Throws<InvalidDataException>(() => StoreConfigLoader.Parse(json, "broken.json"));

        Assert.StartsWith("broken.json:", error.Message);
        Assert.Contains(expectedInMessage, error.Message);
    }
}
