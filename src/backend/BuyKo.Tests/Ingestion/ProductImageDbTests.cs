using BuyKo.Data.DbServices;
using BuyKo.Tests.Database;
using Microsoft.EntityFrameworkCore;
using static BuyKo.Tests.TestData;

namespace BuyKo.Tests.Ingestion;

/// <summary>What the photo step reads from PostgreSQL and writes back.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class ProductImageDbTests(DatabaseFixture database)
{
    [Fact]
    public async Task ProductsWithoutPhoto_ThatASourceStoreHasAPhotoOf_ComeOldestFirst_WithThosePhotos()
    {
        var withPhoto = Product(1, offers: [WithImage(Offer(1, 100), "https://store-1.example/1.jpg")]);
        withPhoto.ImageUrl = "/images/1/1.webp";
        var db = database.Seed(
            withPhoto,
            Product(2, categoryId: 2, offers: [WithImage(Offer(1, 100), "https://store-1.example/2.jpg"),
                WithImage(Offer(3, 90, inStock: false), "https://store-3.example/2.jpg"), Offer(2, 80)]),
            Product(3, offers: [Offer(1, 100)]),                                          // no photo anywhere
            Product(4, offers: [WithImage(Offer(2, 100), "https://store-2.example/4.jpg")]), // only a store not asked
            Product(5, offers: [WithImage(Offer(3, 100), "https://store-3.example/5.jpg")]));

        var found = await new ProductImageDbService(db).GetProductsWithoutImageAsync(["store-1", "store-3"], afterId: 0, limit: 10);

        Assert.Equal(new[] { 2, 5 }, found.Select(p => p.ProductId));
        Assert.Equal(2, found[0].CategoryId);
        Assert.Equal(
            new[] { ("store-1", "https://store-1.example/2.jpg", true), ("store-3", "https://store-3.example/2.jpg", false) },
            found[0].Sources.Select(s => (s.StoreCode, s.Url, s.InStock)).Order());

        Assert.Equal(new[] { 2 }, (await new ProductImageDbService(db).GetProductsWithoutImageAsync(["store-1", "store-3"], afterId: 0, limit: 1))
            .Select(p => p.ProductId));
        Assert.Equal(new[] { 5 }, (await new ProductImageDbService(db).GetProductsWithoutImageAsync(["store-1", "store-3"], afterId: 2, limit: 10))
            .Select(p => p.ProductId)); // the next page
    }

    [Fact]
    public async Task SavedPhoto_TakesTheProductOutOfTheQueue()
    {
        var db = database.Seed(Product(7, offers: [WithImage(Offer(1, 100), "https://store-1.example/7.jpg")]));
        var images = new ProductImageDbService(db);

        await images.SetImageAsync(7, "/images/1/7.webp");

        await using var check = database.NewContext();
        Assert.Equal("/images/1/7.webp", (await check.Products.SingleAsync(p => p.Id == 7)).ImageUrl);
        Assert.Empty(await images.GetProductsWithoutImageAsync(["store-1"], 0, 10));
    }

    [Fact]
    public async Task Import_KeepsTheStoresPhotoLink_UpToDate()
    {
        var db = database.Seed();
        var import = new OfferImport("x1", null, "Royal Canin", null, "https://store-1.example/p", null, 2m,
            Data.Entities.PackUnit.Kg, 500m, null, true, "https://store-1.example/old.jpg");
        var offers = new OfferImportDbService(db);

        await offers.UpsertOffersAsync(1, 1, [import], Now);
        await offers.UpsertOffersAsync(1, 1, [import with { ImageUrl = "https://store-1.example/new.jpg" }], Now.AddDays(1));

        await using var check = database.NewContext();
        Assert.Equal("https://store-1.example/new.jpg", (await check.Offers.SingleAsync(o => o.ExternalId == "x1")).ImageUrl);
    }

    private static Data.Entities.OfferEntity WithImage(Data.Entities.OfferEntity offer, string url)
    {
        offer.ImageUrl = url;
        return offer;
    }
}
