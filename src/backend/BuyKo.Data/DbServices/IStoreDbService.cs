using BuyKo.Data.Entities;

namespace BuyKo.Data.DbServices;

public interface IStoreDbService
{
    /// <summary>All connected stores, ordered by id.</summary>
    Task<IReadOnlyList<StoreEntity>> GetAllAsync(CancellationToken ct = default);
}
