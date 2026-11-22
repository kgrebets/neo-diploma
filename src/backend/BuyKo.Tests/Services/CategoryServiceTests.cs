using BuyKo.Data.DbServices;
using BuyKo.Services.Categories;
using BuyKo.Tests.Database;
using static BuyKo.Tests.TestData;

namespace BuyKo.Tests.Services;

[Collection(DatabaseCollection.Name)]
public sealed class CategoryServiceTests(DatabaseFixture database)
{
    [Fact]
    public async Task GetAll_ReturnsCategoriesInOrder_WithProductCounts()
    {
        var db = database.Seed(Product(1, categoryId: 1), Product(2, categoryId: 1));
        var service = new CategoryService(new CategoryDbService(db), new ProductDbService(db));

        var categories = await service.GetAllAsync();

        Assert.Equal(new[] { "cat-food", "dog-food" }, categories.Select(c => c.Slug));
        Assert.Equal(new[] { 2, 0 }, categories.Select(c => c.ProductCount));
    }
}
