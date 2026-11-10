using BuyKo.Data.Entities;
using BuyKo.Data.InMemory;

namespace BuyKo.Data.DbServices;

internal sealed class CategoryDbService(InMemoryDatabase db) : ICategoryDbService
{
    public Task<IReadOnlyList<CategoryEntity>> GetAllAsync(CancellationToken ct = default)
    {
        IReadOnlyList<CategoryEntity> categories = db.Categories
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Id)
            .ToList();

        return Task.FromResult(categories);
    }
}
