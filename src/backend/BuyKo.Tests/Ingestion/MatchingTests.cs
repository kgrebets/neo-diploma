using BuyKo.Data.Entities;
using BuyKo.Ingestion.Matching;

namespace BuyKo.Tests.Ingestion;

/// <summary>Automatic matching v1 (<see cref="OfferMatcher"/>) on entities in memory, with titles as the stores write them.</summary>
public sealed class MatchingTests
{
    private const int PetHouse = 1;
    private const int MasterZoo = 2;
    private const int Rost = 3;
    private static readonly DateTimeOffset Now = new(2026, 11, 22, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("Royal Canin сухий корм д/котів FIT32", null, "32 canin fit royal")]
    [InlineData("Royal Canin сухий корм д/котів FIT32", "ROYAL CANIN", "fit")] // 32 is Royal Canin's protein share
    [InlineData("Brit Care Cat Sterilised 32", "Brit", "32 care sterilised")]
    [InlineData("Корм для котів «Мяу!» з м'ясом", null, "мясом мяу")]
    [InlineData("Opti Meal корм сухий д/котів Sterilised", "Optimeal", "sterilised")]
    public void DistinctiveWords_SplitLettersFromDigits_DropBrandAndGenericWords(string title, string? brand, string expected)
    {
        Assert.Equal(expected, string.Join(' ', MatchText.Distinctive(title, brand).Order(StringComparer.Ordinal)));
    }

    [Fact]
    public void FirstOffer_BecomesAProduct_NamedWithItsPackSize()
    {
        var offer = Offer(PetHouse, "Royal Canin Indoor 27", "Royal Canin", 2, PackUnit.Kg);
        offer.ImageUrl = "https://pethouse.ua/images/indoor-27.jpg";
        var brands = new List<BrandEntity>();
        var products = new List<ProductEntity>();

        var result = OfferMatcher.Match([offer], brands, products, Now);

        var product = Assert.Single(result.NewProducts);
        Assert.Equal("Royal Canin Indoor 27, 2 кг", product.Name);
        Assert.Null(product.ImageUrl); // a store's link is never the product photo: the photo step uploads our own copy
        Assert.Equal(("Royal Canin", "royal-canin"), (product.Brand.Name, product.Brand.Slug));
        Assert.Equal("royal-canin-indoor", product.LineKey);
        Assert.Equal((2m, PackUnit.Kg, 1), (product.PackSizeValue, product.PackSizeUnit, product.CategoryId));
        Assert.Same(offer, Assert.Single(product.Offers));
        Assert.Equal((MatchStatus.Auto, (decimal?)null), (offer.MatchStatus, offer.MatchScore));
        Assert.Single(brands);
    }

    [Fact]
    public void SameItemInAnotherStore_JoinsTheProduct()
    {
        var petHouse = Offer(PetHouse, "Royal Canin Indoor 27", "Royal Canin", 2, PackUnit.Kg);
        var masterZoo = Offer(MasterZoo, "Сухий корм для дорослих котів Royal Canin Indoor 27", "ROYAL CANIN", 2000, PackUnit.G);

        var result = OfferMatcher.Match([petHouse, masterZoo], [], [], Now);

        var product = Assert.Single(result.NewProducts);
        Assert.Equal(new[] { PetHouse, MasterZoo }, product.Offers.Select(o => o.StoreId));
        Assert.Equal(1, result.Matched);
        Assert.Equal(1.000m, masterZoo.MatchScore);
    }

    [Fact]
    public void OfferWithoutBrand_FindsAKnownBrandInTheTitle()
    {
        // РОСТ has no brand in its data, and writes "ProPlan" and "FIT32" where others write "Pro Plan" and "Fit 32".
        var royal = Offer(PetHouse, "Royal Canin Fit 32", "Royal Canin", 400, PackUnit.G);
        var proPlan = Offer(PetHouse, "Pro Plan Delicate індичка", "Pro Plan", 1.5m, PackUnit.Kg);
        var rostRoyal = Offer(Rost, "Royal Canin сухий корм д/котів FIT32", null, 0.4m, PackUnit.Kg);
        var rostProPlan = Offer(Rost, "ProPlan корм сухий д/котів Delicate Індичка", null, 1.5m, PackUnit.Kg);

        var result = OfferMatcher.Match([royal, proPlan, rostRoyal, rostProPlan], [], [], Now);

        Assert.Equal(2, result.NewProducts.Count);
        Assert.Equal(2, result.Matched);
        Assert.Equal(new[] { PetHouse, Rost }, result.NewProducts[0].Offers.Select(o => o.StoreId));
        Assert.Equal(new[] { PetHouse, Rost }, result.NewProducts[1].Offers.Select(o => o.StoreId));
    }

    [Fact]
    public void OtherPackSize_IsAnotherProductOfTheSameLine()
    {
        var small = Offer(PetHouse, "Royal Canin Indoor 27", "Royal Canin", 400, PackUnit.G);
        var big = Offer(MasterZoo, "Royal Canin Indoor 27", "Royal Canin", 2, PackUnit.Kg);

        var result = OfferMatcher.Match([small, big], [], [], Now);

        Assert.Equal(2, result.NewProducts.Count);
        Assert.All(result.NewProducts, p => Assert.Equal("royal-canin-indoor", p.LineKey));
        Assert.Same(result.NewProducts[0].Brand, result.NewProducts[1].Brand);
    }

    [Fact]
    public void DifferentLine_IsNotMatched()
    {
        // {sterilised} vs {sterilised, 7}: 0.5 is below the threshold — better two cards than comparing different food.
        var sterilised = Offer(PetHouse, "Royal Canin Sterilised", "Royal Canin", 2, PackUnit.Kg);
        var senior = Offer(MasterZoo, "Royal Canin Sterilised 7+", "Royal Canin", 2, PackUnit.Kg);

        var result = OfferMatcher.Match([sterilised, senior], [], [], Now);

        Assert.Equal(2, result.NewProducts.Count);
        Assert.Equal(0, result.Matched);
    }

    [Fact]
    public void TwoItemsOfOneStore_NeverShareAProduct()
    {
        var first = Offer(PetHouse, "Brit Care Cat", "Brit", 2, PackUnit.Kg);
        var second = Offer(PetHouse, "Brit Care Cat", "Brit", 2, PackUnit.Kg);

        var result = OfferMatcher.Match([first, second], [], [], Now);

        Assert.Equal(2, result.NewProducts.Count);
        Assert.Equal("brit-care", result.NewProducts[0].LineKey);
        Assert.Null(result.NewProducts[1].LineKey); // the unique (brand, line, pack size) index stays satisfied
    }

    [Fact]
    public void ExistingProduct_GetsTheOfferWithItsId()
    {
        var brand = new BrandEntity { Id = 7, Name = "Optimeal", Slug = "optimeal" };
        var product = new ProductEntity
        {
            Id = 42, Name = "Optimeal Sterilised індичка овес, 800 г", Brand = brand, BrandId = 7, CategoryId = 1,
            PackSizeValue = 800, PackSizeUnit = PackUnit.G,
        };
        var known = Offer(PetHouse, "Optimeal Sterilised індичка та овес", "Optimeal", 800, PackUnit.G);
        known.MatchStatus = MatchStatus.Auto;
        product.Offers.Add(known);
        var offer = Offer(Rost, "Opti Meal корм сухий д/котів Sterilised індичка овес", null, 800, PackUnit.G);

        var result = OfferMatcher.Match([offer], [brand], [product], Now);

        Assert.Empty(result.NewProducts);
        Assert.Equal((42, MatchStatus.Auto), (offer.ProductId, offer.MatchStatus));
    }

    [Fact]
    public void OfferWithoutPackSizeOrBrand_Waits()
    {
        var noPack = Offer(PetHouse, "Royal Canin Indoor", "Royal Canin", null, null);
        var noBrand = Offer(Rost, "Клуб4Лапи Преміум сухий корм д/котів КУРКА", null, 0.9m, PackUnit.Kg);

        var result = OfferMatcher.Match([noPack, noBrand], [], [], Now);

        Assert.Equal((1, 1, 0), (result.NoPackSize, result.NoBrand, result.NewProducts.Count));
        Assert.All(new[] { noPack, noBrand }, o => Assert.Equal(MatchStatus.Pending, o.MatchStatus));
    }

    private static int _nextId;

    private static OfferEntity Offer(int storeId, string title, string? brand, decimal? pack, PackUnit? unit) => new()
    {
        Id = ++_nextId,
        StoreId = storeId,
        ExternalId = $"x{_nextId}",
        CategoryId = 1,
        Title = title,
        Brand = brand,
        Url = "https://shop.test/p",
        PackSizeValue = pack,
        PackSizeUnit = unit,
        Price = 100,
        InStock = true,
        LastSeenAt = Now,
    };
}
