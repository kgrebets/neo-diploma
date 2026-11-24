using System.Text.Encodings.Web;
using System.Text.Json;
using BuyKo.Data.Entities;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Extraction;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Tests.Ingestion;

/// <summary>
/// The shipped stores/rost.json against a page shaped like РОСТ's (Magento 2): no hydration data, only schema.org
/// JSON-LD blocks — WebSite, BreadcrumbList and an array of Product with offers; the pack size is only in the name.
/// </summary>
public sealed class RostTests
{
    private static readonly Uri CatalogPage = new("https://rostmarket.com.ua/korm/filter/type-of-product:sukhyi-korm-dlia-kotiv-sukhyi-korm/p/2/");

    [Fact]
    public void ReadsProductsFromSchemaOrgMarkup()
    {
        var html = RostPage(
            Product("4476098", "Корм сухий д/стереліз.котів Optimeal з індичкою 4кг", 1836, "korm-d-sterilizovanih-kotiv-z-indichkoju-4kg-opti-meal"),
            Product("4087533", "Royal Canin сухий корм д/котів FIT32 0.4кг", 201, "royal-canin-fit32-0-4kg"));

        var page = CatalogPageExtractor.Extract(html, CatalogPage, Rost());

        Assert.Null(page.LastPage); // the total is only in the HTML
        Assert.Equal(new[] { "4476098", "4087533" }, page.ProductIds);

        var optimeal = page.Offers[0];
        Assert.Equal(("rost", "РОСТ", "4476098"), (optimeal.StoreId, optimeal.StoreName, optimeal.ProductId));
        Assert.Equal("Корм сухий д/стереліз.котів Optimeal з індичкою", optimeal.Name);
        Assert.Equal(("4кг", new PackSize(4, PackUnit.Kg)), (optimeal.PackSizeText, optimeal.PackSize));
        Assert.Equal((1836m, true), (optimeal.Price!.Value, optimeal.InStock));
        Assert.Equal("https://rostmarket.com.ua/korm-d-sterilizovanih-kotiv-z-indichkoju-4kg-opti-meal.html", optimeal.Url?.AbsoluteUri);
        Assert.Equal("https://rostmarket.com.ua/media/catalog/product/4476098.jpg", optimeal.ImageUrl?.AbsoluteUri);

        // "FIT32" is part of the name, not a pack size; "0.4кг" is.
        Assert.Equal(("Royal Canin сухий корм д/котів FIT32", new PackSize(0.4m, PackUnit.Kg)), (page.Offers[1].Name, page.Offers[1].PackSize));
    }

    [Theory]
    [InlineData("http://schema.org/InStock", true)]
    [InlineData("https://schema.org/InStock", true)]
    [InlineData("http://schema.org/OutOfStock", false)]
    [InlineData("http://schema.org/PreOrder", false)]
    public void AvailabilityDecidesTheStock(string availability, bool inStock)
    {
        var html = RostPage(Product("1", "МЯУ корм сухий д/котів М'ясо 300г", 57, "miau-300g", availability));

        Assert.Equal(inStock, Assert.Single(CatalogPageExtractor.Extract(html, CatalogPage, Rost()).Offers).InStock);
    }

    [Fact]
    public void PageWithoutProductMarkup_HasNoProducts()
    {
        // Past the last page Magento shows "no products": only WebSite and BreadcrumbList remain.
        var page = CatalogPageExtractor.Extract(RostPage(), CatalogPage, Rost());

        Assert.Equal(0, page.ProductCount);
    }

    private static StoreConfig Rost() =>
        StoreConfigLoader.LoadDirectory(Path.Combine(AppContext.BaseDirectory, "stores")).Single(s => s.Id == "rost");

    private static string RostPage(params object[] products)
    {
        var options = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        var website = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["@context"] = "http://schema.org", ["@type"] = "WebSite", ["url"] = "https://rostmarket.com.ua/", ["name"] = "Rost",
        }, options);
        var breadcrumbs = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["@context"] = "http://schema.org", ["@type"] = "BreadcrumbList", ["itemListElement"] = Array.Empty<object>(),
        }, options);
        var list = products.Length > 0
            ? $"""<script type="application/ld+json">{JsonSerializer.Serialize(products, options)}</script>"""
            : "";

        return $"""
            <!doctype html><html lang="uk"><head>
            <script type="application/ld+json">{website}</script>
            <script type="application/ld+json">{breadcrumbs}</script>
            {list}
            </head><body><ol class="products list items product-items"></ol>
            <script type="text/x-magento-init">"not schema.org"</script></body></html>
            """;
    }

    private static Dictionary<string, object> Product(string sku, string name, decimal price, string slug,
        string availability = "http://schema.org/InStock") => new()
    {
        ["@context"] = "http://schema.org",
        ["@type"] = "Product",
        ["name"] = name,
        ["offers"] = new Dictionary<string, object>
        {
            ["@type"] = "http://schema.org/Offer",
            ["price"] = price,
            ["url"] = $"https://rostmarket.com.ua/{slug}.html",
            ["priceCurrency"] = "UAH",
            ["availability"] = availability,
        },
        ["sku"] = sku,
        ["image"] = $"https://rostmarket.com.ua/media/catalog/product/{sku}.jpg",
    };
}
