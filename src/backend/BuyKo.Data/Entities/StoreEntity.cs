namespace BuyKo.Data.Entities;

/// <summary>Online store that is one of BuyKo's data sources.</summary>
public sealed class StoreEntity
{
    public required int Id { get; set; }

    public required string Name { get; set; }

    public required string WebsiteUrl { get; set; }

    public string? LogoUrl { get; set; }

    /// <summary>When product data was last successfully imported from this store.</summary>
    public DateTimeOffset? LastSyncAt { get; set; }
}
