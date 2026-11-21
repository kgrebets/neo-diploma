using BuyKo.Data.Entities;
using BuyKo.Ingestion.Extraction;
using BuyKo.Ingestion.Output;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Tests.Ingestion;

public sealed class ParsingTests
{
    [Theory]
    [InlineData("400 грамм", 400, PackUnit.G)]
    [InlineData("400 грамів", 400, PackUnit.G)]
    [InlineData("700 грам", 700, PackUnit.G)]
    [InlineData("85г", 85, PackUnit.G)]
    [InlineData("2 кг", 2, PackUnit.Kg)]
    [InlineData("1,5 кг", 1.5, PackUnit.Kg)]
    [InlineData("1.9 KG", 1.9, PackUnit.Kg)]
    [InlineData("200 + 200 грамм", 400, PackUnit.G)]
    [InlineData("8+2 кг", 10, PackUnit.Kg)]
    [InlineData("1,5 кг + 400 г", 1.9, PackUnit.Kg)]
    [InlineData("2 кг + 400 г", 2.4, PackUnit.Kg)]
    [InlineData("1 л + 500 мл", 1.5, PackUnit.L)]
    [InlineData("1,5 л", 1.5, PackUnit.L)]
    [InlineData("500 мл", 500, PackUnit.Ml)]
    [InlineData("10 шт.", 10, PackUnit.Pcs)]
    public void PackSizeParser_ReadsStoreLabels(string label, double value, PackUnit unit)
    {
        Assert.True(PackSizeParser.TryParse(label, out var pack));
        Assert.Equal(new PackSize((decimal)value, unit), pack);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12 x 85 г")]
    [InlineData("великий мішок")]
    [InlineData("0 кг")]
    [InlineData("2 ящики")]
    [InlineData("2 кг + 3 шт")]
    [InlineData("400 г + 8")]
    public void PackSizeParser_RejectsWhatItDoesNotUnderstand(string? label)
    {
        Assert.False(PackSizeParser.TryParse(label, out _));
    }

    [Theory]
    [InlineData("Royal Canin Kitten Maine Coon 4кг", "4кг", 4, PackUnit.Kg)]
    [InlineData("Royal Canin Sterilised 7+, 1,2 кг + 300 г", "1,2 кг + 300 г", 1.5, PackUnit.Kg)]
    [InlineData("Royal Canin Regular Sterilised 37 400 г", "400 г", 400, PackUnit.G)]
    [InlineData("Royal Canin Kitten 2 кг + контейнер у подарунок", "2 кг", 2, PackUnit.Kg)]
    [InlineData("Optimeal Adult Cat Chicken 200 г + 100 г у подарунок", "200 г + 100 г", 300, PackUnit.G)]
    [InlineData("Royal Canin Regular Sterilised 7+ 1,5 кг", "1,5 кг", 1.5, PackUnit.Kg)]
    [InlineData("Royal Canin Sterilised 7+ 8 кг + 2 кг", "8 кг + 2 кг", 10, PackUnit.Kg)]
    [InlineData("Hill's Science Plan Mature Adult 7 + Sterilised Cat 1,5 кг - курка", "1,5 кг", 1.5, PackUnit.Kg)]
    [InlineData("Brit Premium by Nature Cat Kitten 300 г, 2+1 шт", "300 г", 300, PackUnit.G)]
    public void PackSizeParser_FindsTheLabelInsideAName(string name, string label, double value, PackUnit unit)
    {
        Assert.True(PackSizeParser.TryFind(name, out var pack, out var index, out var length));
        Assert.Equal(new PackSize((decimal)value, unit), pack);
        Assert.Equal(label, name.Substring(index, length));
    }

    [Theory]
    [InlineData("Royal Canin Kitten")]
    [InlineData("Hill's Science Plan Mature Adult 7+")]
    [InlineData("Brit Care 3in1")]
    public void PackSizeParser_NameWithoutLabel_FindsNothing(string name)
    {
        Assert.False(PackSizeParser.TryFind(name, out _, out _, out _));
    }

    [Theory]
    [InlineData("199,75", 199.75)]
    [InlineData("4037.50", 4037.5)]
    [InlineData("2 050,00 ₴", 2050)]
    [InlineData("1 234 грн", 1234)]
    [InlineData("2.050", 2050)]
    [InlineData("905", 905)]
    public void PriceParser_ReadsPrices(string text, double expected)
    {
        Assert.Equal((decimal)expected, PriceParser.Parse(text));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("немає")]
    [InlineData("0,00")]
    public void PriceParser_NoPositiveNumber_GivesNull(string? text)
    {
        Assert.Null(PriceParser.Parse(text));
    }

    [Fact]
    public void OfferLine_ShowsNameStorePackAndPrice()
    {
        Assert.Equal("Royal Canin Indoor 27 — PetHouse — 400 г — 199,75 ₴", OfferLine.Format(Offer()));
    }

    [Fact]
    public void OfferLine_MarksOutOfStock()
    {
        Assert.Equal("Royal Canin Indoor 27 — PetHouse — 400 г — немає в наявності", OfferLine.Format(Offer() with { InStock = false }));
    }

    [Fact]
    public void OfferLine_UnrecognizedPack_ShowsStoreLabel()
    {
        var offer = Offer() with { PackSizeText = "12 x 85 г", PackSize = null };

        Assert.Equal("Royal Canin Indoor 27 — PetHouse — 12 x 85 г — 199,75 ₴", OfferLine.Format(offer));
    }

    [Theory]
    [InlineData(2050, "2 050 ₴")]
    [InlineData(1814.75, "1 814,75 ₴")]
    [InlineData(345.5, "345,50 ₴")]
    public void OfferLine_FormatsMoneyTheUkrainianWay(double value, string expected)
    {
        // The group separator is a (narrow) non-breaking space, depending on the ICU version.
        Assert.Equal(expected, OfferLine.Money((decimal)value).Replace(' ', ' ').Replace(' ', ' '));
    }

    private static ScrapedOffer Offer() => new(
        StoreId: "pethouse",
        StoreName: "PetHouse",
        ProductId: "330",
        VariantId: "3928",
        Name: "Royal Canin Indoor 27",
        Brand: "Royal Canin",
        Url: new Uri("https://pethouse.ua/ua/shop/koshkam/suhoi-korm/royalcanin/royal-canin-indoor-27/"),
        PackSizeText: "400 грамів",
        PackSize: new PackSize(400, PackUnit.G),
        Price: 199.75m,
        OldPrice: 235m,
        InStock: true);
}
