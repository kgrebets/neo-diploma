namespace BuyKo.Data.Entities;

/// <summary>Product category, e.g. "Корм для котів".</summary>
public sealed class CategoryEntity
{
    public required int Id { get; set; }

    /// <summary>URL-friendly unique key used by the API and frontend routes, e.g. "cat-food".</summary>
    public required string Slug { get; set; }

    public required string Name { get; set; }

    public required string ImageUrl { get; set; }

    public int SortOrder { get; set; }
}
