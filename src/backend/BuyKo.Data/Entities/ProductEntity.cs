namespace BuyKo.Data.Entities;

/// <summary>
/// Normalized product: one real-world item (one pack size) matched across stores. Table <c>products</c>.
/// Store-specific prices live in <see cref="Offers"/>.
/// </summary>
public sealed class ProductEntity
{
    public int Id { get; set; }

    /// <summary>Display title as shoppers see it, including the pack size.</summary>
    public required string Name { get; set; }

    public int BrandId { get; set; }

    public BrandEntity Brand { get; set; } = null!;

    public required int CategoryId { get; set; }

    public CategoryEntity Category { get; set; } = null!;

    /// <summary>Pack size value, e.g. 2 for "2 кг". Different pack sizes are different products.</summary>
    public required decimal PackSizeValue { get; set; }

    public required PackUnit PackSizeUnit { get; set; }

    public string? ImageUrl { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// Groups pack-size variants of one product line (e.g. "royal-canin-indoor-27" for 400 г / 2 кг / 10 кг).
    /// Each variant is still a separate product with its own offers. Null when the product has no variants.
    /// </summary>
    public string? LineKey { get; set; }

    /// <summary>Characteristics in display order (a jsonb column).</summary>
    public List<ProductAttribute> Attributes { get; set; } = [];

    /// <summary>Offers matched to this product.</summary>
    public List<OfferEntity> Offers { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
