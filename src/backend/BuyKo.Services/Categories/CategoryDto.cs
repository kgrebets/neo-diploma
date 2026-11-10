namespace BuyKo.Services.Categories;

/// <summary>Category card for the home page grid and catalog filters.</summary>
public sealed record CategoryDto(int Id, string Slug, string Name, string ImageUrl, int ProductCount);
