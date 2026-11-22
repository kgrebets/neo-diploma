using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.DbServices;

internal sealed class StoreDbService(BuyKoDbContext db) : IStoreDbService
{
    public async Task<IReadOnlyList<StoreEntity>> GetAllAsync(CancellationToken ct = default) =>
        await db.Stores.AsNoTracking().OrderBy(s => s.Id).ToListAsync(ct);
}
