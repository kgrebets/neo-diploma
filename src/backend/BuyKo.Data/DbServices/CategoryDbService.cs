using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.DbServices;

internal sealed class CategoryDbService(BuyKoDbContext db) : ICategoryDbService
{
    public async Task<IReadOnlyList<CategoryEntity>> GetAllAsync(CancellationToken ct = default) =>
        await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Id)
            .ToListAsync(ct);
}
