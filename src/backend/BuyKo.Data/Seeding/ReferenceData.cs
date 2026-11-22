using BuyKo.Data.Entities;

namespace BuyKo.Data.Seeding;

/// <summary>Data every environment needs. The migration inserts it (EF Core <c>HasData</c>).</summary>
internal static class ReferenceData
{
    public const int CatFood = 1;
    public const int DogFood = 2;
    public const int Treats = 3;
    public const int CatLitter = 4;
    public const int Toys = 5;
    public const int Accessories = 6;
    public const int CareHygiene = 7;
    public const int Vitamins = 8;

    /// <summary>Catalog categories; the slugs are used by the API, the frontend and the worker's store configs.</summary>
    public static CategoryEntity[] Categories() =>
    [
        Category(CatFood, "cat-food", "Корм для котів"),
        Category(DogFood, "dog-food", "Корм для собак"),
        Category(Treats, "treats", "Ласощі"),
        Category(CatLitter, "cat-litter", "Наповнювачі для котів"),
        Category(Toys, "toys", "Іграшки"),
        Category(Accessories, "accessories", "Аксесуари"),
        Category(CareHygiene, "care-hygiene", "Догляд та гігієна"),
        Category(Vitamins, "vitamins", "Вітаміни та добавки"),
    ];

    private static CategoryEntity Category(int id, string slug, string name) => new()
    {
        Id = id,
        Slug = slug,
        Name = name,
        ImageUrl = $"/images/categories/{slug}.svg",
        SortOrder = id,
    };
}
