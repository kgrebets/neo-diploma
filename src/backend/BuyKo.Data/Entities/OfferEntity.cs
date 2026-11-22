namespace BuyKo.Data.Entities;

/// <summary>
/// A store's offer: one pack size of an item as the store shows it, with price and availability. Table <c>offers</c>.
/// The worker writes it; <see cref="ProductId"/> appears after matching it to a normalized product.
/// </summary>
public sealed class OfferEntity
{
    public int Id { get; set; }

    public required int StoreId { get; set; }

    public StoreEntity Store { get; set; } = null!;

    /// <summary>Id of this pack size in the store: variant id (PetHouse, MasterZoo) or SKU (РОСТ). Unique per store.</summary>
    public required string ExternalId { get; set; }

    /// <summary>Store's id of the product that groups its pack sizes, when the store has one.</summary>
    public string? ExternalProductId { get; set; }

    /// <summary>BuyKo category of the catalog the offer came from.</summary>
    public required int CategoryId { get; set; }

    /// <summary>Normalized product; null until matched.</summary>
    public int? ProductId { get; set; }

    public MatchStatus MatchStatus { get; set; } = MatchStatus.Pending;

    /// <summary>Confidence of an automatic match, 0–1.</summary>
    public decimal? MatchScore { get; set; }

    /// <summary>Name in the store.</summary>
    public required string Title { get; set; }

    /// <summary>Brand as the store writes it.</summary>
    public string? Brand { get; set; }

    /// <summary>Product page in the store.</summary>
    public required string Url { get; set; }

    public string? ImageUrl { get; set; }

    /// <summary>The store's pack size label as is, e.g. "1,5 кг + 400 г".</summary>
    public string? PackSizeText { get; set; }

    /// <summary>Recognized pack size; null when the label was not recognized.</summary>
    public decimal? PackSizeValue { get; set; }

    public PackUnit? PackSizeUnit { get; set; }

    /// <summary>Current price per pack, UAH. Offers without a recognizable price are not stored.</summary>
    public required decimal Price { get; set; }

    /// <summary>Regular price before a store discount, when the store shows one.</summary>
    public decimal? OldPrice { get; set; }

    public required bool InStock { get; set; }

    /// <summary>When the worker first saw the offer.</summary>
    public DateTimeOffset FirstSeenAt { get; set; }

    /// <summary>
    /// Start of the last import that saw the offer in the catalog, i.e. when the price was last checked.
    /// Equal to <see cref="StoreEntity.LastSyncAt"/> when the offer was seen in the store's last successful import.
    /// </summary>
    public required DateTimeOffset LastSeenAt { get; set; }
}
