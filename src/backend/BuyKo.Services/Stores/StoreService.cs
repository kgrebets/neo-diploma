using BuyKo.Data.DbServices;

namespace BuyKo.Services.Stores;

internal sealed class StoreService(IStoreDbService storeDb) : IStoreService
{
    public async Task<IReadOnlyList<StoreDto>> GetAllAsync(CancellationToken ct = default)
    {
        var stores = await storeDb.GetAllAsync(ct);

        return stores
            .Select(s => new StoreDto(s.Id, s.Name, s.WebsiteUrl, s.LogoUrl, s.LastSyncAt))
            .ToList();
    }
}
