using System.Globalization;
using System.Net;
using BuyKo.Data.Entities;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Extraction;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Tests.Ingestion;

/// <summary>
/// The shipped stores/zoolandia.json against a page shaped like Zoolandia's: no JSON with prices, only product cards
/// in the markup — a title link, the brand and product id in the card's form, one button per pack size with the price,
/// old price and stock in data attributes (entity-encoded, as the site writes them).
/// </summary>
public sealed class ZoolandiaTests
{
    private static readonly Uri CatalogPage = new("https://zoolandia.com.ua/ua/shop/koshkam/suhoy-korm-dlya-koshek?page=2");

    [Fact]
    public void ReadsProductCardsWithOneButtonPerPackSize()
    {
        var html = ZoolandiaPage(Card(4227, "Royal Canin",
            "Royal Canin (Роял Канін) Sterilised 7+ - Сухий корм для кастрованих котів та кішок старше 7 років",
            "royal-canin-sterilised-7_-korm-dlya-kastrirovannih-kotov-i-koshek-starshe-7-let",
            Button(8370, "400 гр", 238m, 280m, stock: true),
            Button(35577, "1.2 кг + 300 гр", 688.5m, 810m, stock: false),
            Button(8362, "1.5 кг", 735.25m, 865m, stock: true, active: true)));

        var page = CatalogPageExtractor.Extract(html, CatalogPage, Zoolandia());

        Assert.Null(page.LastPage); // the crawl ends on a repeated page
        Assert.Equal(new[] { "4227" }, page.ProductIds);
        Assert.Equal(3, page.Offers.Count);

        var small = page.Offers[0];
        Assert.Equal(("zoolandia", "Zoolandia", "Royal Canin", "8370"), (small.StoreId, small.StoreName, small.Brand, small.VariantId));
        Assert.Equal("Royal Canin Sterilised 7+", small.Name);
        Assert.Equal("https://zoolandia.com.ua/ua/product/royal-canin-sterilised-7_-korm-dlya-kastrirovannih-kotov-i-koshek-starshe-7-let.html",
            small.Url?.AbsoluteUri);
        Assert.Equal(("400 гр", new PackSize(400, PackUnit.G)), (small.PackSizeText, small.PackSize));
        Assert.Equal((238m, (decimal?)280m, true), (small.Price, small.OldPrice, small.InStock));

        // data-stock="false" is out of stock whatever the button looks like. The promo 1.2 + 0.3 kg has a regular 1.5 kg twin,
        // so it is left without a pack size (see PromoPackOfTheSameAmountAsARegularPack_WaitsWithoutPackSize).
        Assert.Equal(("1.2 кг + 300 гр", (PackSize?)null, 688.5m, false),
            (page.Offers[1].PackSizeText, page.Offers[1].PackSize, page.Offers[1].Price, page.Offers[1].InStock));
        Assert.Equal((735.25m, (decimal?)865m, true), (page.Offers[2].Price, page.Offers[2].OldPrice, page.Offers[2].InStock));
    }

    [Theory]
    [InlineData("Royal Canin (Роял Канін) Sterilised 7+ - Сухий корм для кастрованих котів та кішок старше 7 років", "Royal Canin Sterilised 7+")]
    [InlineData("Brit Care (Брит Кеа) Grain Free Sterilized Sensitive - Беззерновий корм для стерилізованих котів із чутливим травленням (кролик)",
        "Brit Care Grain Free Sterilized Sensitive - кролик")]
    [InlineData("Acana (Акана) Homestead Harvest – Сухий корм з куркою, індичкою і качкою для котів", "Acana Homestead Harvest")]
    [InlineData("Bonacibo Adult Cat Lamb&Rice (Бонасібо) корм для дорослих котів всіх порід з чутливим шлунком", "Bonacibo Adult Cat Lamb&Rice")]
    [InlineData("Purina Pro Plan (Про План)Adult Sterilised Renal Plus Rabbit - Сухий корм для кастрованих кішок (кролик)",
        "Purina Pro Plan Adult Sterilised Renal Plus Rabbit - кролик")]
    [InlineData("Brit Premium (Brit Premium) by Nature Cat Sterilized Chicken - Сухий корм з куркою для дорослих стерилізованих котів",
        "Brit Premium by Nature Cat Sterilized Chicken")]
    [InlineData("Brit Premium by Nature Cat Sterilized Lamb -  Сухий корм для стерилізованих котів", "Brit Premium by Nature Cat Sterilized Lamb")]
    [InlineData("Monge (Монж) Monoprotein Sterilised Cat Beef – Сухий монопротеїновий корм для стерилізованих котів та кішок (з яловичиною)",
        "Monge Monoprotein Sterilised Cat Beef - з яловичиною")]
    [InlineData("Purina Pro Plan (Про План) Adult Sterilised Vital Functions Salmon- Сухий корм для кастрованих кішок (лосось)",
        "Purina Pro Plan Adult Sterilised Vital Functions Salmon - лосось")]
    [InlineData("Brit Premium (Брит Преміум) by Nature Cat Kitten Chicken - Сухий корм для кошенят (1-12 міс)", "Brit Premium by Nature Cat Kitten Chicken")]
    [InlineData("Orijen (Оріджен) Original Cat корм для котів всіх порід (з курчам)", "Orijen Original Cat - з курчам")]
    [InlineData("Royal Canin (Роял Канін) Fit -32 - Сухий корм для дорослих котів", "Royal Canin Fit -32")]
    public void Titles_LoseTheCyrillicBrandAndTheDescription_KeepTheFlavor(string title, string expected)
    {
        var html = ZoolandiaPage(Card(1, "Brand", title, "slug", Button(1, "2 кг", 500m, 500m, stock: true)));

        Assert.Equal(expected, Assert.Single(CatalogPageExtractor.Extract(html, CatalogPage, Zoolandia()).Offers).Name);
    }

    [Fact]
    public void PromoPackOfTheSameAmountAsARegularPack_WaitsWithoutPackSize()
    {
        var html = ZoolandiaPage(Card(4227, "Royal Canin", "Royal Canin (Роял Канін) Sterilised 7+ - Сухий корм", "rc-7",
            Button(1, "1.2 кг + 300 гр", 688.5m, 810m, stock: true),
            Button(2, "1.5 кг", 735.25m, 865m, stock: true),
            Button(3, "8+2кг", 3900m, 4200m, stock: true),
            Button(4, "1.6 кг + 400гр", 800m, 900m, stock: true)));

        var offers = CatalogPageExtractor.Extract(html, CatalogPage, Zoolandia()).Offers;

        // 1.5 kg is sold as a regular pack, so the promo 1.2 + 0.3 waits; 8+2 and 1.6 + 0.4 have no regular twin.
        Assert.Equal(new PackSize?[] { null, new(1.5m, PackUnit.Kg), new(10, PackUnit.Kg), new(2, PackUnit.Kg) }, offers.Select(o => o.PackSize));
        Assert.Equal("1.2 кг + 300 гр", offers[0].PackSizeText);
    }

    [Fact]
    public void Photo_IsTakenFromSrc_OrFromDataSrcOfLazyCards_AsAnAbsoluteLink()
    {
        // The first cards of a page have the photo in src; the rest load lazily and keep it in data-src.
        var eager = Card(1, "Brit", "Brit Care Sterilized - Сухий корм", "eager", Button(1, "2 кг", 500m, 500m, stock: true));
        var lazy = Card(2, "Brit", "Brit Care Kitten - Сухий корм", "lazy", Button(2, "2 кг", 500m, 500m, stock: true))
            .Replace("<img src=", "<img class=\"lazy\" data-src=", StringComparison.Ordinal);

        var offers = CatalogPageExtractor.Extract(ZoolandiaPage(eager, lazy), CatalogPage, Zoolandia()).Offers;

        Assert.Equal(
            new[] { "https://zoolandia.com.ua/images/products_new/x355/eager.jpg?v=2", "https://zoolandia.com.ua/images/products_new/x355/lazy.jpg?v=2" },
            offers.Select(o => o.ImageUrl?.AbsoluteUri));
    }

    [Fact]
    public void PageWithoutCards_HasNoProducts()
    {
        Assert.Equal(0, CatalogPageExtractor.Extract(ZoolandiaPage(), CatalogPage, Zoolandia()).ProductCount);
    }

    private static StoreConfig Zoolandia() =>
        StoreConfigLoader.LoadDirectory(Path.Combine(AppContext.BaseDirectory, "stores")).Single(s => s.Id == "zoolandia");

    private static string ZoolandiaPage(params string[] cards) => $$"""
        <!DOCTYPE html><html lang="uk"><head>
        <script type="application/ld+json">{"@context":"https://schema.org","@graph":[{"@type":"ItemList","itemListElement":[]}]}</script>
        <style>.product-grid{width:calc(100% / 3)} .product-grid__img img{display:block}</style>
        </head><body><div class="catalog__content-inner">
        {{string.Concat(cards)}}
        </div><a href="/ua/shop/koshkam/suhoy-korm-dlya-koshek?page=3">3</a></body></html>
        """;

    private static string Card(int id, string brand, string title, string slug, params string[] buttons)
    {
        var url = $"/ua/product/{slug}.html";
        return $"""
            <div class="product-grid"><div class="product-grid__layout"><div class="product-grid__card">
              <div class="hb_labels"><div class="product-page__banner product-page__banner--stock"><span>Готовий до відправлення</span></div></div>
              <div class="product-grid__item">
                <div class="product-grid__img"><a href="{url}"><img src="/images/products_new/x355/{slug}.jpg?v=2" alt="{WebUtility.HtmlEncode(title)}"></a></div>
                <form class="product-grid__content" method="GET" action="/ua/to_cart" data-ga4-item-brand="{Encode(brand)}" data-ga4-item-name="{Encode(title)}">
                  <input type="hidden" name="product_id" value="{id}">
                  <div class="product-grid__meta"><div class="product-grid__sku ">Артикул: 2560015</div></div>
                  <div class="product-grid__caption">
                    <a href="{url}" class="product-grid__caption-title" title="{WebUtility.HtmlEncode(title)}">{WebUtility.HtmlEncode(title)}</a>
                  </div>
                  <div class="product-grid__cost" data-cost><span class="product-grid__cost-price" data-price-new>735.25 грн</span></div>
                  <div class="product-grid__variants" role="group" aria-label="Вибір варіанта">
                    {string.Concat(buttons)}
                  </div>
                </form>
              </div>
            </div></div></div>
            """;
    }

    /// <summary>
    /// The shown price is rounded ("1204.88 грн"); the raw one is the unrounded discount ("1204.875"), here with
    /// extra decimals, so a config that read it would fail the price asserts.
    /// </summary>
    private static string Button(int attr, string label, decimal price, decimal oldPrice, bool stock, bool active = false) => $"""
        <button type="button" class="product-grid__variant-btn {(active ? "is-active" : "is-disabled")}"
                data-attr="{attr}" data-ga4-item-variant="{Encode(label)}"
                data-price="{Shown(price)}" data-price-raw="{Raw(price)}" data-price-old="{Shown(oldPrice)}" data-price-old-raw="{Raw(oldPrice)}"
                data-sku="R448399" data-stock="{(stock ? "true" : "false")}">
          <span class="product-grid__variant-label">
            {label}
          </span>
        </button>
        """;

    private static string Shown(decimal price) => price.ToString("0.00", CultureInfo.InvariantCulture) + " грн";

    private static string Raw(decimal price) => (price + 0.0025m).ToString(CultureInfo.InvariantCulture);

    /// <summary>Every character but letters and digits as a hex entity, the way the site writes data attributes: "Royal&amp;#x20;Canin".</summary>
    private static string Encode(string text) =>
        string.Concat(text.Select(c => char.IsAsciiLetterOrDigit(c) ? c.ToString() : $"&#x{(int)c:X};"));
}
