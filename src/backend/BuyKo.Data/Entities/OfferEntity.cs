namespace BuyKo.Data.Entities;

/// <summary>A store's offer for a product: price, availability and a link to the store page.</summary>
public sealed class OfferEntity
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public required int StoreId { get; set; }

    public StoreEntity Store { get; set; } = null!;

    /// <summary>Current price per pack, UAH.</summary>
    public required decimal Price { get; set; }

    /// <summary>Regular price before a store discount, when the store shows one.</summary>
    public decimal? OldPrice { get; set; }

    public required bool InStock { get; set; }

    public required string Url { get; set; }

    /// <summary>When this price was last checked in the store.</summary>
    public required DateTimeOffset UpdatedAt { get; set; }
}
