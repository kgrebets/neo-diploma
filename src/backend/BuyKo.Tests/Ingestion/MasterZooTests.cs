using BuyKo.Data.Entities;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Extraction;
using BuyKo.Ingestion.Parsing;
using static BuyKo.Tests.Ingestion.IngestionTestData;

namespace BuyKo.Tests.Ingestion;

/// <summary>
/// The shipped stores/masterzoo.json against a page shaped like MasterZoo's: no product names, named variants
/// with their own links, stock as "stockStatus.type", pack size in an attribute, relative links.
/// </summary>
public sealed class MasterZooTests
{
    private static readonly Uri CatalogPage = new("https://masterzoo.ua/ua/catalog/koti/korm-dlya-kotv/sukhiy-korm-dlya-kishok/?page=2");

    [Fact]
    public void ReadsNamedVariantsWithLinksPricesAndStock()
    {
        var html = MasterZooPage(
            Product(11849, "Pro Plan", "catalog/koti/korm-dlya-kotv/pro-plan/renal-plus",
                Variant(14646, "Сухий корм для котів Pro Plan Sterilised Adult Renal Plus 400 г - індичка", "400 г", 246, 246, "in_stock"),
                Variant(14645, "Сухий корм для котів Pro Plan Sterilised Adult Renal Plus 1,5 кг - індичка", "1,5 кг", 632, 790, "in_stock"),
                Variant(14647, "Сухий корм для котів Pro Plan Sterilised Adult Renal Plus 10 кг - індичка", "10 кг", 4129, 4129, "out_of_stock")));

        var page = CatalogPageExtractor.Extract(html, CatalogPage, MasterZoo());

        Assert.Equal(12, page.LastPage);
        Assert.Equal(1, page.ProductCount);
        Assert.Equal(new[] { "11849" }, page.ProductIds);
        Assert.Equal(3, page.Offers.Count);

        var small = page.Offers[0];
        Assert.Equal("Сухий корм для котів Pro Plan Sterilised Adult Renal Plus - індичка", small.Name);
        Assert.Equal(("masterzoo", "MasterZoo", "Pro Plan", "14646"), (small.StoreId, small.StoreName, small.Brand, small.VariantId));
        Assert.Equal("https://masterzoo.ua/ua/catalog/koti/korm-dlya-kotv/pro-plan/renal-plus/?packing=14646", small.Url?.AbsoluteUri);
        Assert.Equal(new PackSize(400, PackUnit.G), small.PackSize);
        Assert.Equal((246m, (decimal?)null, true), (small.Price, small.OldPrice, small.InStock));
        Assert.Equal("https://assets.masterzoo.ua/product-variant/images/variant-14646-main.jpg", small.ImageUrl?.AbsoluteUri);
        Assert.Equal("https://assets.masterzoo.ua/product-variant/images/variant-14645-main.jpg", page.Offers[1].ImageUrl?.AbsoluteUri);

        Assert.Equal((632m, (decimal?)790m, true), (page.Offers[1].Price, page.Offers[1].OldPrice, page.Offers[1].InStock));
        Assert.False(page.Offers[2].InStock);
    }

    [Fact]
    public void PromoPackAndNameWithoutPackLabelAreKeptReadable()
    {
        var html = MasterZooPage(
            Product(1, "Royal Canin", "catalog/koti/rc-kitten",
                Variant(1, "Сухий корм для кошенят Royal Canin Kitten 2 кг", "2 кг", 909, 909, "in_stock"),
                Variant(2, "Сухий корм для кошенят Royal Canin Kitten (акція)", "1,5 кг + 400 г", 700, 800, "in_stock")));

        var offers = CatalogPageExtractor.Extract(html, CatalogPage, MasterZoo()).Offers;

        Assert.Equal("Сухий корм для кошенят Royal Canin Kitten", offers[0].Name);
        Assert.Equal("Сухий корм для кошенят Royal Canin Kitten (акція)", offers[1].Name);
        Assert.Equal(new PackSize(1.9m, PackUnit.Kg), offers[1].PackSize);
    }

    [Fact]
    public void MissingPackAttribute_IsTakenFromTheName()
    {
        // Seen on MasterZoo: "variantAttributes": [] while the name says "2 кг"; "4кг" is written without a space.
        var html = MasterZooPage(
            Product(24418, "Club 4 Paws", "catalog/koti/club-4-paws-urinary",
                Variant(24184, "Сухий корм для котів Club 4 Paws Premium Urinary 2 кг - курка", null, 416, 416, "in_stock")),
            Product(2, "Royal Canin", "catalog/koti/rc-maine-coon",
                Variant(5, "Сухий корм для кошенят Royal Canin Kitten Maine Coon 4кг", "4 кг", 1900, 1900, "in_stock")));

        var offers = CatalogPageExtractor.Extract(html, CatalogPage, MasterZoo()).Offers;

        Assert.Equal(("Сухий корм для котів Club 4 Paws Premium Urinary - курка", "2 кг"), (offers[0].Name, offers[0].PackSizeText));
        Assert.Equal(new PackSize(2, PackUnit.Kg), offers[0].PackSize);
        Assert.Equal(("Сухий корм для кошенят Royal Canin Kitten Maine Coon", new PackSize(4, PackUnit.Kg)), (offers[1].Name, offers[1].PackSize));
    }

    [Fact]
    public void ContradictionBetweenNameAndAttribute_StaysVisible()
    {
        // Seen on MasterZoo: the name (and the price) say 8 kg, the "packing" attribute says 1.5 kg.
        var html = MasterZooPage(
            Product(21926, "Reflex Plus", "catalog/koti/reflex-plus-kitten",
                Variant(27367, "Сухий корм для кошенят Reflex Plus Kitten 8 кг - курка", "1,5 кг", 2342, 2342, "in_stock")));

        var offer = Assert.Single(CatalogPageExtractor.Extract(html, CatalogPage, MasterZoo()).Offers);

        Assert.Equal("Сухий корм для кошенят Reflex Plus Kitten 8 кг - курка", offer.Name);
        Assert.Equal(new PackSize(1.5m, PackUnit.Kg), offer.PackSize);
    }

    [Fact]
    public void ProductWithoutVariantsOrNames_IsSkipped()
    {
        // MasterZoo products have no name of their own: without variants there is nothing to show.
        var html = MasterZooPage(Product(1, "Brit", "catalog/koti/brit"));

        var page = CatalogPageExtractor.Extract(html, CatalogPage, MasterZoo());

        Assert.Equal(0, page.ProductCount);
        Assert.Empty(page.Offers);
    }

    private static StoreConfig MasterZoo() =>
        StoreConfigLoader.LoadDirectory(Path.Combine(AppContext.BaseDirectory, "stores")).Single(s => s.Id == "masterzoo");

    private static string MasterZooPage(params object[] products) => FlightPage(new
    {
        data = new
        {
            pagination = new { currentPage = 1, perPage = 40, totalPages = 12, totalItems = 459 },
            products,
        },
    });

    private static object Product(int id, string brand, string link, params object[] variants) => new
    {
        id,
        link,
        brands = new[] { new { id = 1, name = brand } },
        productVariants = variants,
    };

    /// <param name="packing">Null: the variant has no attributes at all.</param>
    private static object Variant(int id, string name, string? packing, decimal price, decimal oldPrice, string stock) => new
    {
        id,
        name,
        link = $"catalog/koti/korm-dlya-kotv/pro-plan/renal-plus/?packing={id}",
        price,
        old_price = oldPrice,
        stockStatus = new { id = stock == "in_stock" ? 6 : 7, type = stock },
        // Every pack size has its own photos, the main one first.
        images = new[]
        {
            $"https://assets.masterzoo.ua/product-variant/images/variant-{id}-main.jpg",
            $"https://assets.masterzoo.ua/product-variant/images/variant-{id}-back.jpg",
        },
        variantAttributes = packing is null
            ? []
            : new[]
            {
                new { name = "Смак", attribute_slug = "taste", value = "індичка" },
                new { name = "Фасування", attribute_slug = "packing", value = packing },
            },
    };
}
