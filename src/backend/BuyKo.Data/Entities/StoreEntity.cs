namespace BuyKo.Data.Entities;

/// <summary>Online store that is one of BuyKo's data sources. Table <c>stores</c>.</summary>
public sealed class StoreEntity
{
    public int Id { get; set; }

    /// <summary>Store key, the same as the worker's config id: "pethouse" for <c>stores/pethouse.json</c>.</summary>
    public required string Code { get; set; }

    public required string Name { get; set; }

    public required string WebsiteUrl { get; set; }

    public string? LogoUrl { get; set; }

    /// <summary>
    /// Start of the last successful import from this store (shown as price freshness). Offers seen in that import have
    /// <see cref="OfferEntity.LastSeenAt"/> equal to it; older ones are no longer in the store's catalog.
    /// </summary>
    public DateTimeOffset? LastSyncAt { get; set; }
}
