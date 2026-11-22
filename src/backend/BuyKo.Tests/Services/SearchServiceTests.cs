using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Services.Search;
using BuyKo.Tests.Database;
using static BuyKo.Tests.TestData;

namespace BuyKo.Tests.Services;

[Collection(DatabaseCollection.Name)]
public sealed class SearchServiceTests(DatabaseFixture database)
{
    private SearchService CreateService(params ProductEntity[] products)
    {
        var db = database.Seed(products);
        return new SearchService(new CategoryDbService(db), new ProductDbService(db));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ро")]
    [InlineData("  ро  ")]
    public async Task Suggest_ShorterThanThreeCharacters_ReturnsNothing(string text)
    {
        var service = CreateService(Product(1, name: "Royal Canin"));

        var result = await service.SuggestAsync(text);

        Assert.Empty(result.Products);
        Assert.Empty(result.Categories);
    }

    [Fact]
    public async Task Suggest_PutsPrefixMatchesFirst()
    {
        var service = CreateService(
            Product(1, name: "Корм Brit для котів"),
            Product(2, name: "Brit Premium"),
            Product(3, name: "Наповнювач"));

        var result = await service.SuggestAsync("bri");

        Assert.Equal(new[] { 2, 1 }, result.Products.Select(p => p.Id));
    }

    [Fact]
    public async Task Suggest_MatchesCategoryNames_AndLimitsProducts()
    {
        var service = CreateService(Enumerable.Range(1, 5).Select(id => Product(id, name: $"Food {id}")).ToArray());

        var byCategory = await service.SuggestAsync("dog");
        var limited = await service.SuggestAsync("food", limit: 2);

        Assert.Equal(new[] { "dog-food" }, byCategory.Categories.Select(c => c.Slug));
        Assert.Equal(2, limited.Products.Count);
    }

    [Fact]
    public async Task Suggest_MinPrice_IgnoresOutOfStock()
    {
        var service = CreateService(Product(1, name: "Royal", offers: [Offer(1, 300m), Offer(2, 200m, inStock: false)]));

        var product = Assert.Single((await service.SuggestAsync("roy")).Products);

        Assert.Equal(300m, product.MinPrice);
    }
}
