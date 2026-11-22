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

        Assert.Equal(new[] { "masterzoo", "pethouse", "rost" }, stores.Select(s => s.Id));
        Assert.All(stores, s => Assert.True(s.Enabled));
        Assert.All(stores, s => Assert.True(s.GetRequestDelay() >= IngestionLimits.MinRequestDelay));
        Assert.All(stores, s => Assert.Equal("cat-food", Assert.Single(s.Catalogs).Category));
    }

    [Fact]
    public void RunOverAllStores_LeavesDisabledOnesOut()
    {
        var (selected, skipped) = StoreSelection.Select(Stores(), storeId: "");

        Assert.Equal(new[] { "a", "c" }, selected.Select(s => s.Id));
        Assert.Equal(new[] { "b" }, skipped.Select(s => s.Id));
    }

    [Theory]
    [InlineData("b", "b")]
    [InlineData(" C ", "c")]
    public void StoreAskedForByName_RunsEvenWhenDisabled(string storeId, string expected)
    {
        var (selected, skipped) = StoreSelection.Select(Stores(), storeId);

        Assert.Equal(expected, Assert.Single(selected).Id);
        Assert.Empty(skipped);
    }

    [Fact]
    public void UnknownStore_SelectsNothing()
    {
        Assert.Empty(StoreSelection.Select(Stores(), "nope").Selected);
    }

    private static List<StoreConfig> Stores()
    {
        var store = IngestionTestData.Store();
        return [store with { Id = "a" }, store with { Id = "b", Enabled = false }, store with { Id = "c" }];
    }

    [Fact]
    public void JsonScriptSourceLoadsWithItsScriptId()
    {
        var json = Valid.Replace("\"nextFlight\"", "\"jsonScript\", \"scriptId\": \"serverApp-state\"", StringComparison.Ordinal);

        var store = StoreConfigLoader.Parse(json, "test.json");

        Assert.Equal((ExtractionSources.JsonScript, "serverApp-state"), (store.Extraction.Source, store.Extraction.ScriptId));
    }

    [Fact]
    public void MinimalConfigLoadsWithDefaults()
    {
        var store = StoreConfigLoader.Parse(Valid, "test.json");

        Assert.Equal(TimeSpan.FromSeconds(1), store.GetRequestDelay());
        Assert.True(store.Enabled);
        Assert.Null(store.Extraction.Variants);
    }

    [Theory]
    [InlineData("\"requestDelayMs\": 1000", "\"requestDelayMs\": 500", "requestDelayMs")]
    [InlineData("\"requestDelayMs\": 1000", "\"requestDelay\": 1000", "requestDelay")]
    [InlineData("\"id\": \"test-shop\"", "\"id\": \"Test Shop\"", "'id'")]
    [InlineData("{page}/", "2/", "{page}")]
    [InlineData("\"..catalog.goods[*]\"", "\"..catalog.goods[x]\"", "extraction.products")]
    [InlineData("\"nextFlight\"", "\"cssSelectors\"", "'cssSelectors' is not supported")]
    [InlineData("\"nextFlight\"", "\"jsonLd\", \"scriptId\": \"x\"", "only with 'jsonScript'")]
    [InlineData("\"nextFlight\"", "\"jsonScript\"", "'extraction.scriptId'")]
    [InlineData("\"nextFlight\"", "\"nextFlight\", \"scriptId\": \"ng-state\"", "only with 'jsonScript'")]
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
