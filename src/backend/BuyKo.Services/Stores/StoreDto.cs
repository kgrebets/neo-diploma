namespace BuyKo.Services.Stores;

/// <summary>Connected online store (data source).</summary>
/// <param name="LastSyncAt">When the store's data was last imported; shown to users as price freshness.</param>
public sealed record StoreDto(int Id, string Name, string WebsiteUrl, string? LogoUrl, DateTimeOffset? LastSyncAt);
