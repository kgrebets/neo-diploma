namespace BuyKo.Data.Entities;

/// <summary>Product category, e.g. "Корм для котів". Table <c>categories</c>.</summary>
public sealed class CategoryEntity
{
    public int Id { get; set; }

    /// <summary>URL-friendly unique key used by the API, frontend routes and store configs, e.g. "cat-food".</summary>
    public required string Slug { get; set; }

    public required string Name { get; set; }

    public required string ImageUrl { get; set; }

    public int SortOrder { get; set; }
}
