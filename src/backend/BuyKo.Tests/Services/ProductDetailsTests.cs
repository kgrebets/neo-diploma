using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Services.Products;
using BuyKo.Tests.Database;
using static BuyKo.Tests.TestData;

namespace BuyKo.Tests.Services;

/// <summary>Product page data: unit prices, price range, pack-size variants and alternatives.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class ProductDetailsTests(DatabaseFixture database)
{
    private ProductService CreateService(params ProductEntity[] products) =>
        new(new ProductDbService(database.Seed(products)));

    [Theory]
    [InlineData(2, PackUnit.Kg, 598, "kg", 299)]
    [InlineData(400, PackUnit.G, 185, "kg", 462.5)]
    [InlineData(10, PackUnit.L, 369, "l", 36.9)]
    [InlineData(200, PackUnit.Ml, 205, "l", 1025)]
    [InlineData(7, PackUnit.Pcs, 119, "pcs", 17)]
    public async Task Offers_HavePricePerBaseUnit(decimal packSize, PackUnit unit, decimal price, string expectedBase, decimal expectedUnitPrice)
    {
        var service = CreateService(Product(1, packSize: packSize, unit: unit, offers: [Offer(1, price)]));

        var product = await service.GetByIdAsync(1);

        Assert.Equal(expectedBase, product!.UnitPriceBase);
        Assert.Equal(expectedUnitPrice, Assert.Single(product.Offers).UnitPrice);
    }

    [Fact]
    public async Task PriceRange_UsesOnlyInStockOffers()
    {
        var service = CreateService(Product(1, offers: [Offer(1, 689m), Offer(2, 500m, inStock: false), Offer(3, 598m)]));

        var product = await service.GetByIdAsync(1);

        Assert.Equal((598m, 689m), (product!.MinPrice!.Value, product.MaxPrice!.Value));
    }

    [Fact]
    public async Task Variants_AreTheLinesPackSizesInStock_SmallestFirst()
    {
        var service = CreateService(
            Product(1, packSize: 2, unit: PackUnit.Kg, lineKey: "indoor", offers: [Offer(1, 598m)]),
            Product(2, packSize: 10, unit: PackUnit.Kg, lineKey: "indoor", offers: [Offer(1, 2745m)]),
            Product(3, packSize: 400, unit: PackUnit.G, lineKey: "indoor", offers: [Offer(1, 185m)]),
            Product(4, packSize: 12, unit: PackUnit.Kg, lineKey: "indoor", offers: [Offer(2, 3230m, inStock: false)]),
            Product(5, packSize: 2.4m, unit: PackUnit.Kg, lineKey: "indoor"),
            Product(6, packSize: 1, unit: PackUnit.Kg, lineKey: "other"));

        var product = await service.GetByIdAsync(1);

        // 12 kg is sold out everywhere and 2.4 kg has no offers: neither is offered as a pack size.
        Assert.Equal(new[] { 3, 1, 2 }, product!.Variants.Select(v => v.Id));
        Assert.Equal(new[] { false, true, false }, product.Variants.Select(v => v.IsCurrent));
        Assert.Equal(new decimal?[] { 185m, 598m, 2745m }, product.Variants.Select(v => v.MinPrice));
    }

    [Fact]
    public async Task Variants_KeepTheCurrentPackSize_EvenSoldOut_AndAreEmptyWhenNothingElseIsLeft()
    {
        var service = CreateService(
            Product(1, packSize: 12, unit: PackUnit.Kg, lineKey: "indoor", offers: [Offer(2, 3230m, inStock: false)]),
            Product(2, packSize: 2, unit: PackUnit.Kg, lineKey: "indoor", offers: [Offer(1, 598m)]),
            Product(3, packSize: 400, unit: PackUnit.G, lineKey: "lonely", offers: [Offer(1, 185m)]),
            Product(4, packSize: 10, unit: PackUnit.Kg, lineKey: "lonely", offers: [Offer(1, 2745m, inStock: false)]));

        Assert.Equal(new[] { 2, 1 }, (await service.GetByIdAsync(1))!.Variants.Select(v => v.Id));
        Assert.Empty((await service.GetByIdAsync(3))!.Variants);
    }

    [Fact]
    public async Task Variants_AreEmpty_WithoutLine()
    {
        var product = await CreateService(Product(1)).GetByIdAsync(1);

        Assert.Empty(product!.Variants);
    }

    [Fact]
    public async Task Similar_SameCategory_ExcludesOwnVariants_AvailableAndClosestInPriceFirst()
    {
        var service = CreateService(
            Product(1, lineKey: "indoor", offers: [Offer(1, 600m)]),
            Product(2, lineKey: "indoor", packSize: 400, unit: PackUnit.G, offers: [Offer(1, 200m)]), // own variant: excluded
            Product(3, offers: [Offer(1, 1000m)]),
            Product(4, offers: [Offer(1, 550m)]),
            Product(5, offers: [Offer(1, 300m, inStock: false)]),                    // unavailable: last
            Product(6, categoryId: 2, offers: [Offer(1, 600m)]));                    // other category: excluded

        var similar = await service.GetSimilarAsync(1);

        Assert.Equal(new[] { 4, 3, 5 }, similar!.Select(p => p.Id));
    }

    [Fact]
    public async Task Similar_RespectsLimit_AndUnknownProductIsNull()
    {
        var service = CreateService(Enumerable.Range(1, 6).Select(id => Product(id)).ToArray());

        Assert.Equal(2, (await service.GetSimilarAsync(1, limit: 2))!.Count);
        Assert.Null(await service.GetSimilarAsync(99));
    }
}
