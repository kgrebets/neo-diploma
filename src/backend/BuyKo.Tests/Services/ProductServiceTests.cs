using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Services.Products;
using BuyKo.Tests.Database;
using static BuyKo.Tests.TestData;

namespace BuyKo.Tests.Services;

[Collection(DatabaseCollection.Name)]
public sealed class ProductServiceTests(DatabaseFixture database)
{
    private ProductService CreateService(params ProductEntity[] products) =>
        new(new ProductDbService(database.Seed(products)));

    [Fact]
    public async Task List_FiltersByCategorySlug()
    {
        var service = CreateService(Product(1, categoryId: 1), Product(2, categoryId: 2), Product(3, categoryId: 1));

        var result = await service.ListAsync(new ProductQuery(Q: null, Category: "cat-food"));

        Assert.Equal(new[] { 1, 3 }, result.Items.Select(p => p.Id));
        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task List_SearchesNameAndBrand_IgnoringCase()
    {
        var service = CreateService(
            Product(1, name: "Сухий корм для котів"),
            Product(2, name: "Іграшка", brand: "Royal Canin"),
            Product(3, name: "Наповнювач"));

        var byName = await service.ListAsync(new ProductQuery(Q: "КОРМ", Category: null));
        var byBrand = await service.ListAsync(new ProductQuery(Q: "  royal ", Category: null));

        Assert.Equal(new[] { 1 }, byName.Items.Select(p => p.Id));
        Assert.Equal(new[] { 2 }, byBrand.Items.Select(p => p.Id));
    }

    [Fact]
    public async Task List_CombinesQueryAndCategory()
    {
        var service = CreateService(
            Product(1, name: "Корм для котів", categoryId: 1),
            Product(2, name: "Корм для собак", categoryId: 2));

        var result = await service.ListAsync(new ProductQuery(Q: "корм", Category: "dog-food"));

        Assert.Equal(new[] { 2 }, result.Items.Select(p => p.Id));
    }

    [Fact]
    public async Task List_ReturnsRequestedPage_AndTotalCount()
    {
        var service = CreateService(Enumerable.Range(1, 5).Select(id => Product(id)).ToArray());

        var result = await service.ListAsync(new ProductQuery(Q: null, Category: null, Page: 2, Limit: 2));

        Assert.Equal(new[] { 3, 4 }, result.Items.Select(p => p.Id));
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.Limit);
    }

    [Fact]
    public async Task List_MinPrice_IgnoresOutOfStockOffers()
    {
        var service = CreateService(
            Product(1, offers: [Offer(1, 300m), Offer(2, 250m, inStock: false), Offer(3, 280m)]));

        var item = Assert.Single((await service.ListAsync(new ProductQuery(null, null))).Items);

        Assert.Equal(280m, item.MinPrice);
        Assert.Equal(2, item.OffersCount);
    }

    [Fact]
    public async Task List_ProductWithoutInStockOffers_HasNoMinPrice()
    {
        var service = CreateService(Product(1, offers: [Offer(1, 300m, inStock: false)]));

        var item = Assert.Single((await service.ListAsync(new ProductQuery(null, null))).Items);

        Assert.Null(item.MinPrice);
        Assert.Equal(0, item.OffersCount);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, ProductQuery.MaxLimit + 1)]
    [InlineData(ProductQuery.MaxPage + 1, 20)]
    public async Task List_RejectsOutOfRangePaging(int page, int limit)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.ListAsync(new ProductQuery(null, null, page, limit)));
    }

    [Fact]
    public async Task GetById_OrdersOffers_InStockCheapestFirst_AndMarksBest()
    {
        var service = CreateService(
            Product(1, offers: [Offer(1, 689m), Offer(2, 598m, inStock: false), Offer(3, 642m)]));

        var product = await service.GetByIdAsync(1);

        Assert.NotNull(product);
        Assert.Equal(new[] { 3, 1, 2 }, product.Offers.Select(o => o.StoreId));
        Assert.Equal(new[] { true, false, false }, product.Offers.Select(o => o.IsBest));
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        Assert.Null(await CreateService().GetByIdAsync(42));
    }
}
