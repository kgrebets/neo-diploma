namespace BuyKo.Ingestion.Configuration;

/// <summary>Which stores one worker run crawls.</summary>
public static class StoreSelection
{
    /// <param name="storeId">The store asked for (<c>--store</c>, <c>Ingestion:Store</c>); empty means every store.</param>
    /// <returns>
    /// The store asked for, even a disabled one (an explicit request), otherwise every enabled store;
    /// <c>Skipped</c> lists the disabled stores a run over all stores leaves out.
    /// </returns>
    public static (IReadOnlyList<StoreConfig> Selected, IReadOnlyList<StoreConfig> Skipped) Select(
        IReadOnlyList<StoreConfig> stores, string? storeId)
    {
        if (!string.IsNullOrWhiteSpace(storeId))
        {
            return (stores.Where(s => s.Id.Equals(storeId.Trim(), StringComparison.OrdinalIgnoreCase)).ToList(), []);
        }

        return (stores.Where(s => s.Enabled).ToList(), stores.Where(s => !s.Enabled).ToList());
    }
}
