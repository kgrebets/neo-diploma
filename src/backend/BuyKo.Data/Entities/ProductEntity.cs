namespace BuyKo.Data.Entities;

/// <summary>
/// Normalized product: one real-world item matched across stores.
/// Store-specific prices live in <see cref="Offers"/>.
/// </summary>
public sealed class ProductEntity
{
    public required int Id { get; set; }

    /// <summary>Display title as shoppers see it, including the pack size.</summary>
    public required string Name { get; set; }

    public required string Brand { get; set; }

    public required int CategoryId { get; set; }

    public CategoryEntity Category { get; set; } = null!;

    /// <summary>Pack size value, e.g. 2 for "2 кг". Different pack sizes are different products.</summary>
    public required decimal PackSizeValue { get; set; }

    public required PackUnit PackSizeUnit { get; set; }

    public string? ImageUrl { get; set; }

    public string? Description { get; set; }

    public List<OfferEntity> Offers { get; set; } = [];
}
