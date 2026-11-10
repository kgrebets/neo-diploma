using BuyKo.Data.Entities;
using BuyKo.Data.InMemory;

namespace BuyKo.Tests;

/// <summary>Small explicit datasets for service tests, independent of the demo seed data.</summary>
internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Database with categories 1 "cat-food", 2 "dog-food" and stores 1–3.</summary>
    public static InMemoryDatabase Database(params ProductEntity[] products) => new(
        categories: [Category(1, "cat-food"), Category(2, "dog-food")],
        stores: [Store(1), Store(2), Store(3)],
        products: products);

    public static ProductEntity Product(
        int id,
        string? name = null,
        int categoryId = 1,
        string brand = "Brand",
        IEnumerable<OfferEntity>? offers = null,
        decimal packSize = 1,
        PackUnit unit = PackUnit.Kg,
        string? lineKey = null) => new()
    {
        Id = id,
        Name = name ?? $"Product {id}",
        Brand = brand,
        CategoryId = categoryId,
        PackSizeValue = packSize,
        PackSizeUnit = unit,
        LineKey = lineKey,
        Offers = offers?.ToList() ?? [],
    };

    public static OfferEntity Offer(int storeId, decimal price, bool inStock = true) => new()
    {
        StoreId = storeId,
        Price = price,
        InStock = inStock,
        Url = $"https://store-{storeId}.example/product",
        UpdatedAt = Now,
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
        Name = $"Store {id}",
        WebsiteUrl = $"https://store-{id}.example",
    };
}
