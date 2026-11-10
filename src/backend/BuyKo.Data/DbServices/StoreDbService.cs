using BuyKo.Data.Entities;
using BuyKo.Data.InMemory;

namespace BuyKo.Data.DbServices;

internal sealed class StoreDbService(InMemoryDatabase db) : IStoreDbService
{
    public Task<IReadOnlyList<StoreEntity>> GetAllAsync(CancellationToken ct = default)
    {
        IReadOnlyList<StoreEntity> stores = db.Stores.OrderBy(s => s.Id).ToList();
        return Task.FromResult(stores);
    }
}
