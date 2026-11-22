using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Services.Optimization;
using BuyKo.Tests.Database;
using static BuyKo.Tests.TestData;

namespace BuyKo.Tests.Services;

[Collection(DatabaseCollection.Name)]
public sealed class OptimizationServiceTests(DatabaseFixture database)
{
    private OptimizationService CreateService(params ProductEntity[] products) =>
        new(new ProductDbService(database.Seed(products)));

    [Fact]
    public async Task ReportsUnavailableLines_AndLeavesThemOutOfThePlans()
    {
        var service = CreateService(
            Product(1, offers: [Offer(1, 100m)]),
            Product(2, offers: [Offer(1, 50m, inStock: false)]));

        var result = await service.OptimizeAsync([new CartLine(1, 1), new CartLine(2, 3), new CartLine(99, 1)]);

        Assert.Equal(new[] { (2, "noOffers"), (99, "notFound") }, result.Unavailable.Select(u => (u.ProductId, u.Reason)));
        Assert.Equal(new[] { 1 }, result.Items.Select(i => i.ProductId));
        Assert.All(result.Plans, plan => Assert.Equal(100m, plan.Total));
    }

    [Fact]
    public async Task ReturnsBothPlans_GroupedByStore_LargestSubtotalFirst()
    {
        var service = CreateService(
            Product(1, offers: [Offer(1, 10m), Offer(2, 12m)]),
            Product(2, offers: [Offer(1, 20m), Offer(2, 15m)]),
            Product(3, offers: [Offer(2, 40m), Offer(3, 35m, inStock: false)]));

        var result = await service.OptimizeAsync([new CartLine(1, 1), new CartLine(2, 2), new CartLine(3, 1)]);

        var cheapest = result.Plans.Single(p => p.Strategy == IOptimizationService.MinTotalPrice);
        var fewest = result.Plans.Single(p => p.Strategy == IOptimizationService.MinStores);

        Assert.Equal(10m + 2 * 15m + 40m, cheapest.Total);
        Assert.Equal(new[] { 2, 1 }, cheapest.Stores.Select(s => s.StoreId));      // store 2: 70 ₴, store 1: 10 ₴
        Assert.Equal(3, cheapest.Stores[0].Units);
        Assert.Equal((1, 12m + 30m + 40m), (fewest.StoresCount, fewest.Total));
        Assert.Equal(12m + 30m + 40m, result.BestSingleStoreTotal);
        Assert.Equal(12m + 40m + 40m, result.MaxTotal);

        // Offers list every store, including out-of-stock ones, for "in other stores".
        Assert.Equal(new[] { 2, 3 }, result.Items.Single(i => i.ProductId == 3).Offers.Select(o => o.StoreId));
    }

    [Fact]
    public async Task RejectsDuplicateProducts()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateService(Product(1)).OptimizeAsync([new CartLine(1, 1), new CartLine(1, 2)]));
    }
}
