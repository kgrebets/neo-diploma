namespace BuyKo.Services.Stores;

public interface IStoreService
{
    /// <summary>All connected stores.</summary>
    Task<IReadOnlyList<StoreDto>> GetAllAsync(CancellationToken ct = default);
}
