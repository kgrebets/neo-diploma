using System.Globalization;
using BuyKo.Data.Entities;

namespace BuyKo.Tests;

/// <summary>
/// Small explicit datasets for service tests, independent of the demo seed data.
/// <see cref="Database.DatabaseFixture.Seed"/> writes them to PostgreSQL: categories 1 "cat-food", 2 "dog-food",
/// stores 1–3 and the given products with their offers.
/// </summary>
internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public static CategoryEntity[] Categories() => [Category(1, "cat-food"), Category(2, "dog-food")];

    public static StoreEntity[] Stores() => [Store(1), Store(2), Store(3)];

    /// <summary>A product with matched offers; offers of one product in one store get the same external id.</summary>
    public static ProductEntity Product(
        int id,
        string? name = null,
        int categoryId = 1,
        string brand = "Brand",
        IEnumerable<OfferEntity>? offers = null,
        decimal packSize = 1,
        PackUnit unit = PackUnit.Kg,
        string? lineKey = null)
    {
        var productName = name ?? $"Product {id}";
        var productOffers = offers?.ToList() ?? [];
        foreach (var offer in productOffers)
        {
            offer.ExternalId = $"p{id.ToString(CultureInfo.InvariantCulture)}";
            offer.CategoryId = categoryId;
            offer.Title = productName;
        }

        return new ProductEntity
        {
            Id = id,
            Name = productName,
            Brand = new BrandEntity { Name = brand, Slug = BrandEntity.SlugOf(brand) },
            CategoryId = categoryId,
            PackSizeValue = packSize,
            PackSizeUnit = unit,
            LineKey = lineKey,
            Offers = productOffers,
            CreatedAt = Now,
            UpdatedAt = Now,
        };
    }

    /// <summary>A matched offer; <see cref="Product"/> fills in its external id, category and title.</summary>
    public static OfferEntity Offer(int storeId, decimal price, bool inStock = true) => new()
    {
        StoreId = storeId,
        ExternalId = "",
        CategoryId = 0,
        Title = "",
        MatchStatus = MatchStatus.Confirmed,
        Price = price,
        InStock = inStock,
        Url = $"https://store-{storeId}.example/product",
        FirstSeenAt = Now,
        LastSeenAt = Now,
    };

    private static CategoryEntity Category(int id, string slug) => new()
    {
        Id = id,
        Slug = slug,
        Name = slug,
        ImageUrl = $"/images/categories/{slug}.svg",
        SortOrder = id,
    };

    private static StoreEntity Store(int id) => new()
    {
        Id = id,
        Code = $"store-{id}",
        Name = $"Store {id}",
        WebsiteUrl = $"https://store-{id}.example",
    };
}
