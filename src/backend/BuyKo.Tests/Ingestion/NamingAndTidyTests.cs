using BuyKo.Data.Entities;
using BuyKo.Ingestion.Matching;

namespace BuyKo.Tests.Ingestion;

/// <summary>
/// Matching rules v1.1 and the catalog after them: words stores write differently, product names
/// (brand + line [+ audience] [, flavor], pack size) and merging duplicates created before the rules.
/// Titles are real ones from MasterZoo, PetHouse and РОСТ.
/// </summary>
public sealed class NamingAndTidyTests
{
    private const int MasterZoo = 1;
    private const int PetHouse = 2;
    private const int Rost = 3;
    private static readonly DateTimeOffset Now = new(2026, 11, 22, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("кошенят", "kitten")]
    [InlineData("стерилізованих", "sterilised")]
    [InlineData("sterilized", "sterilised")]
    [InlineData("neutered", "sterilised")]
    [InlineData("куркою", "chicken")]
    [InlineData("індичка", "turkey")]
    [InlineData("лососем", "salmon")]
    [InlineData("indoor", "indoor")]
    public void Canonical_BringsSpellingsAndLanguagesToOneWord(string token, string expected)
    {
        Assert.Equal(expected, MatchText.Canonical(token));
    }

    [Theory]
    [InlineData("Сухий корм для котів Royal Canin Regular Sterilised 37", "sterilised")]
    [InlineData("Royal Canin сухий корм д/котів STERILISED", "sterilised")]
    [InlineData("Royal Canin Sterilised 7+", "7 sterilised")]
    [InlineData("Royal Canin Hair & Skin Care", "hair skin")]
    [InlineData("Сухий корм для кошенят Royal Canin Mother & Babycat", "babycat kitten")]
    public void RoyalCanin_RangeCareAndProteinShare_AreNoise(string title, string expected)
    {
        Assert.Equal(expected, string.Join(' ', MatchText.Distinctive(title, "Royal Canin").Order(StringComparer.Ordinal)));
    }

    [Theory]
    [InlineData("Сухий корм для котів Royal Canin Indoor 27", "Royal Canin", "Royal Canin Indoor 27")]
    [InlineData("Royal Canin Indoor 27", "Royal Canin", "Royal Canin Indoor 27")]
    [InlineData("Сухий корм для кошенят Royal Canin Kitten Sterilised", "Royal Canin", "Royal Canin Kitten Sterilised")]
    [InlineData("Сухий корм для котів, які живуть в приміщенні Royal Canin Indoor 27", "Royal Canin", "Royal Canin Indoor 27")]
    [InlineData("Сухий корм для котів Club 4 Paws Premium - кролик", "Club 4 Paws", "Club 4 Paws Premium, кролик")]
    [InlineData("Сухий корм для стерилізованих котів Optimeal з індичкою", "Optimeal", "Optimeal для стерилізованих котів, індичка")]
    [InlineData("Royal Canin сухий корм д/котів STERILISED", "Royal Canin", "Royal Canin Sterilised")]
    [InlineData("Royal Canin сухий корм д/кошенят KITTEN", "Royal Canin", "Royal Canin Kitten")]
    [InlineData("ProPlan корм сухий д/стерилізованих котів Індичка", "Pro Plan", "Pro Plan для стерилізованих котів, індичка")]
    [InlineData("FARMINA GF Корм сухий д/стериліз.котів курка/гранат 156407", "Farmina", "Farmina GF для стерилізованих котів, курка та гранат")]
    [InlineData("Pro Plan VD корм сухий д/котів EN з розладом ШКТ", "Pro Plan", "Pro Plan VD EN з розладом ШКТ")]
    [InlineData("Набір сухого і вологого корму для котів Brit Care Sterilized", "Brit", "Набір сухого і вологого корму Brit Care Sterilized")]
    // Another name of the brand goes with the brand words: the catalog's brand comes first.
    [InlineData("Клуб4Лапи Преміум сухий корм д/котів КУРКА", "Club 4 Paws", "Club 4 Paws Преміум, курка")]
    [InlineData("Purina Pro Plan Adult Sterilised Renal Plus Rabbit - кролик", "Pro Plan", "Pro Plan Adult Sterilised Renal Plus, кролик")]
    // The flavor is said once, in Ukrainian, after the line: English flavor words leave the line with their "with", "&", "and".
    [InlineData("Brit Care Grain Free Sterilized Sensitive - кролик", "Brit Care", "Brit Care Grain Free Sterilized Sensitive, кролик")]
    [InlineData("Savory Gourmand Turkey and Duck - індичка/качка", "Savory", "Savory Gourmand, індичка та качка")]
    [InlineData("Monge Monoprotein Sterilised Cat Beef - з яловичиною", "Monge", "Monge Monoprotein Sterilised Cat, яловичина")]
    [InlineData("Savory Kitten Chicken With Fresh Turkey", "Savory", "Savory Kitten, курка та індичка")]
    [InlineData("Bonacibo Adult Cat Chicken&Rice with Anchovy", "BonaCibo", "BonaCibo Adult Cat, курка, рис та анчоус")]
    [InlineData("Farmina N&D GF Cat Chicken&Pomegranate Neutered Adult - курка/гранат", "Farmina", "Farmina N&D GF Cat Neutered Adult, курка та гранат")]
    [InlineData("Сухий корм для котів Carnilove Duck & Pheasant Hairball Control - качка та фазан", "Carnilove", "Carnilove Hairball Control, качка та фазан")]
    [InlineData("Сухий корм для котів Brit Premium by Nature Cat Sterilized Salmon - курка", "Brit Premium", "Brit Premium by Nature Cat Sterilized, лосось та курка")]
    [InlineData("Сухий корм для котів Nature's Protection Urinary з білою рибою", "Nature's Protection", "Nature's Protection Urinary, біла риба")]
    // What only looks like a flavor stays: a number before it, "&" between other words, a store's own flavor text.
    [InlineData("Orijen Six Fish", "Orijen", "Orijen Six Fish")]
    [InlineData("Royal Canin Hair & Skin Care", "Royal Canin", "Royal Canin Hair & Skin Care")]
    [InlineData("Сухий корм для котів Optimeal Beauty Podium - морепродукти", "Optimeal Beauty", "Optimeal Beauty Podium, морепродукти")]
    [InlineData("Сухий корм для котів Acana Wild Prairie - курка, овес, спельта та гранат", "Acana", "Acana Wild Prairie, курка, овес, спельта та гранат")]
    public void Name_IsBrandLineAudienceAndFlavor_WithoutTheCategory(string title, string brand, string expected)
    {
        Assert.Equal(expected, ProductNaming.Clean(title, brand));
    }

    [Fact]
    public void SameFoodUnderThreeStoreNames_IsOneProduct_NamedWithoutTheCategory()
    {
        var masterZoo = Offer(MasterZoo, "Сухий корм для котів Royal Canin Regular Sterilised 37", "Royal Canin", 400, PackUnit.G);
        var petHouse = Offer(PetHouse, "Royal Canin Sterilised", "Royal Canin", 400, PackUnit.G);
        var rost = Offer(Rost, "Royal Canin сухий корм д/котів STERILISED", null, 0.4m, PackUnit.Kg);
        var senior = Offer(PetHouse, "Royal Canin Sterilised 7+", "Royal Canin", 400, PackUnit.G);
        var products = new List<ProductEntity>();

        var result = OfferMatcher.Match([masterZoo, petHouse, rost, senior], [], products, Now);
        CatalogTidier.Tidy(products, Now);

        Assert.Equal(2, result.NewProducts.Count);
        var sterilised = result.NewProducts[0];
        Assert.Equal(new[] { MasterZoo, PetHouse, Rost }, sterilised.Offers.Select(o => o.StoreId));
        Assert.Equal("Royal Canin Sterilised, 400 г", sterilised.Name); // PetHouse's plain title wins
        Assert.Equal("Royal Canin Sterilised 7+, 400 г", result.NewProducts[1].Name);
    }

    [Fact]
    public void KittenPrefix_AndFlavorInAnotherLanguage_StillMatch()
    {
        var kittenZoo = Offer(MasterZoo, "Сухий корм для кошенят Royal Canin Kitten Sterilised", "Royal Canin", 400, PackUnit.G);
        var kittenHouse = Offer(PetHouse, "Royal Canin Kitten Sterilised", "Royal Canin", 400, PackUnit.G);
        var britZoo = Offer(MasterZoo, "Сухий корм для котів Brit Care Cat Grain Free Sterilized Weight Control - качка та індичка", "Brit", 2, PackUnit.Kg);
        var britHouse = Offer(PetHouse, "Brit Care Cat Grain Free Sterilized & Weight Control Duck & Turkey", "Brit", 2, PackUnit.Kg);

        var result = OfferMatcher.Match([kittenZoo, kittenHouse, britZoo, britHouse], [], [], Now);

        Assert.Equal(2, result.Matched);
        Assert.All(result.NewProducts, p => Assert.Equal(2, p.Offers.Count));
    }

    [Fact]
    public void FlavorOnOneSideOnly_IsNotHeldAgainstThePair()
    {
        var zoo = Offer(MasterZoo, "Сухий корм для котів Brit Care Cat Grain Free Sterilized Weight Control - качка та індичка", "Brit Care", 2, PackUnit.Kg);
        var house = Offer(PetHouse, "Brit Care Cat Grain Free Sterilized & Weight Control", "Brit Care", 2, PackUnit.Kg);

        var result = OfferMatcher.Match([zoo, house], [], [], Now);

        Assert.Equal(1, result.Matched);
        Assert.Equal(1.000m, house.MatchScore);
    }

    [Fact]
    public void OfferWithoutFlavor_DoesNotPickOneOfSeveralFlavors()
    {
        // MasterZoo sells the line in two flavors; a title without a flavor fits both, so it fits neither.
        var rabbit = Offer(MasterZoo, "Сухий корм для котів Club 4 Paws Premium - кролик", "Club 4 Paws", 2, PackUnit.Kg);
        var chicken = Offer(MasterZoo, "Сухий корм для котів Club 4 Paws Premium - курка", "Club 4 Paws", 2, PackUnit.Kg);
        var plain = Offer(PetHouse, "Club 4 Paws Premium", "Club 4 Paws", 2, PackUnit.Kg);
        var rabbitHouse = Offer(Rost, "Club 4 Paws Premium Rabbit", "Club 4 Paws", 2, PackUnit.Kg);

        var result = OfferMatcher.Match([rabbit, chicken, plain, rabbitHouse], [], [], Now);

        Assert.Equal(3, result.NewProducts.Count); // rabbit (+ РОСТ's Rabbit), chicken, plain
        Assert.Equal(new[] { MasterZoo, Rost }, result.NewProducts[0].Offers.Select(o => o.StoreId));
        Assert.Same(plain, Assert.Single(result.NewProducts[2].Offers));
    }

    [Fact]
    public void Tidy_MergesDuplicatesMadeByOlderRules_IntoTheOlderProduct()
    {
        var brand = new BrandEntity { Id = 1, Name = "Royal Canin", Slug = "royal-canin" };
        var older = Product(4, brand, "Сухий корм для котів Royal Canin Regular Sterilised 37, 400 г",
            Offer(MasterZoo, "Сухий корм для котів Royal Canin Regular Sterilised 37", "Royal Canin", 400, PackUnit.G));
        var newer = Product(989, brand, "Royal Canin Sterilised, 400 г",
            Offer(PetHouse, "Royal Canin Sterilised", "Royal Canin", 400, PackUnit.G),
            Offer(Rost, "Royal Canin сухий корм д/котів STERILISED", null, 0.4m, PackUnit.Kg));
        newer.ImageUrl = "/images/1/989.webp";
        var products = new List<ProductEntity> { older, newer };

        var result = CatalogTidier.Tidy(products, Now);

        Assert.Same(newer, Assert.Single(result.Removed));
        Assert.Equal("/images/1/989.webp", older.ImageUrl); // the photo moves with the offers, the file stays where it is
        Assert.Same(older, Assert.Single(products));
        Assert.Equal(new[] { MasterZoo, PetHouse, Rost }, older.Offers.Select(o => o.StoreId).Order());
        Assert.All(older.Offers, o => Assert.Equal(4, o.ProductId));
        Assert.Empty(newer.Offers);
        Assert.Equal("Royal Canin Sterilised, 400 г", older.Name);
        Assert.Equal("royal-canin-sterilised", older.LineKey);
    }

    [Fact]
    public void Tidy_NeverMergesTwoItemsOfOneStore_NorConfirmedProducts()
    {
        var brand = new BrandEntity { Id = 1, Name = "Royal Canin", Slug = "royal-canin" };
        var a = Product(1, brand, "Royal Canin Sterilised, 400 г", Offer(PetHouse, "Royal Canin Sterilised", "Royal Canin", 400, PackUnit.G));
        var b = Product(2, brand, "Royal Canin Sterilised, 400 г", Offer(PetHouse, "Royal Canin Sterilised", "Royal Canin", 400, PackUnit.G));
        var confirmed = Product(3, brand, "Royal Canin Sterilised (перевірено), 400 г", Offer(Rost, "Royal Canin STERILISED", null, 400, PackUnit.G));
        confirmed.Offers[0].MatchStatus = MatchStatus.Confirmed;

        var result = CatalogTidier.Tidy([a, b, confirmed], Now);

        Assert.Empty(result.Removed);
        Assert.Equal("royal-canin-sterilised", a.LineKey);
        Assert.Null(b.LineKey); // same line and pack size as a: only one may have the key
        Assert.Equal("Royal Canin Sterilised (перевірено), 400 г", confirmed.Name);
    }

    [Fact]
    public void AnotherNameOfABrand_IsTheSameBrand_ForMatching()
    {
        // "Purina Pro Plan" (PetHouse, Zoolandia) is "Pro Plan" (MasterZoo, РОСТ); "Клуб4Лапи" in a РОСТ title is Club 4 Paws.
        var proPlan = new BrandEntity { Id = 4, Name = "Pro Plan", Slug = "pro-plan" };
        var club = new BrandEntity { Id = 5, Name = "Club 4 Paws", Slug = "club-4-paws" };
        var zoo = Offer(MasterZoo, "Сухий корм для кошенят Pro Plan Kitten - курка", "Pro Plan", 400, PackUnit.G);
        var house = Offer(PetHouse, "Purina Pro Plan Kitten Chicken", "Purina Pro Plan", 400, PackUnit.G);
        var clubZoo = Offer(MasterZoo, "Сухий корм для котів Club 4 Paws Premium - курка", "Club 4 Paws", 2, PackUnit.Kg);
        var clubRost = Offer(Rost, "Клуб4Лапи Преміум сухий корм д/котів КУРКА", null, 2, PackUnit.Kg);

        var brands = new List<BrandEntity> { proPlan, club };
        var result = OfferMatcher.Match([zoo, house, clubZoo, clubRost], brands, [], Now);

        Assert.Equal(2, brands.Count); // no "Purina Pro Plan", no "Клуб 4 Лапи"
        Assert.Equal(2, result.Matched);
        Assert.Equal(1.000m, house.MatchScore); // "Purina" goes with the brand words, it is not a distinctive word
        Assert.Equal(1.000m, clubRost.MatchScore); // "Преміум" = "Premium"
        Assert.Equal(["Pro Plan Kitten, курка, 400 г", "Club 4 Paws Premium, курка, 2 кг"], result.NewProducts.Select(p => p.Name));
    }

    [Fact]
    public void BrandUnderAnotherName_JoinsTheCatalogBrand_AndItsDuplicatesMerge()
    {
        var proPlan = new BrandEntity { Id = 4, Name = "Pro Plan", Slug = "pro-plan" };
        var purina = new BrandEntity { Id = 31, Name = "Purina Pro Plan", Slug = "purina-pro-plan" };
        var club = new BrandEntity { Id = 45, Name = "Клуб 4 Лапи", Slug = "клуб-4-лапи" };
        var older = Product(10, proPlan, "Pro Plan Kitten, курка, 400 г",
            Offer(MasterZoo, "Сухий корм для кошенят Pro Plan Kitten - курка", "Pro Plan", 400, PackUnit.G));
        var newer = Product(900, purina, "Purina Pro Plan Kitten Chicken, 400 г",
            Offer(PetHouse, "Purina Pro Plan Kitten Chicken", "Purina Pro Plan", 400, PackUnit.G));
        var clubOnly = Product(901, club, "Клуб 4 Лапи Premium, 400 г",
            Offer(PetHouse, "Клуб 4 Лапи Premium Hairball Control", "Клуб 4 Лапи", 400, PackUnit.G));
        var brands = new List<BrandEntity> { proPlan, purina, club };
        var products = new List<ProductEntity> { older, newer, clubOnly };

        var gone = BrandNames.Tidy(brands, products);
        var result = CatalogTidier.Tidy(products, Now);

        Assert.Same(purina, Assert.Single(gone));
        Assert.Equal(["Pro Plan", "Club 4 Paws"], brands.Select(b => b.Name)); // no "Club 4 Paws" yet: the row is renamed
        Assert.Equal("club-4-paws", club.Slug);
        Assert.Same(newer, Assert.Single(result.Removed));
        Assert.Equal(new[] { MasterZoo, PetHouse }, older.Offers.Select(o => o.StoreId).Order());
        Assert.Equal("Club 4 Paws Premium Hairball Control, 400 г", clubOnly.Name);
    }

    private static int _nextId;

    private static ProductEntity Product(int id, BrandEntity brand, string name, params OfferEntity[] offers)
    {
        var product = new ProductEntity
        {
            Id = id, Name = name, Brand = brand, BrandId = brand.Id, CategoryId = 1,
            PackSizeValue = 400, PackSizeUnit = PackUnit.G,
        };
        foreach (var offer in offers)
        {
            offer.ProductId = id;
            offer.MatchStatus = MatchStatus.Auto;
            product.Offers.Add(offer);
        }

        return product;
    }

    private static OfferEntity Offer(int storeId, string title, string? brand, decimal pack, PackUnit unit) => new()
    {
        Id = Interlocked.Increment(ref _nextId),
        StoreId = storeId,
        ExternalId = $"t{_nextId}",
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
