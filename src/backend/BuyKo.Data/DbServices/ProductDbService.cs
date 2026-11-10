using BuyKo.Data.Entities;
using BuyKo.Data.InMemory;

namespace BuyKo.Data.DbServices;

internal sealed class ProductDbService(InMemoryDatabase db) : IProductDbService
{
    public Task<EntityPage<ProductEntity>> SearchAsync(ProductSearchCriteria criteria, CancellationToken ct = default)
    {
        IEnumerable<ProductEntity> query = db.Products;

        if (criteria.CategorySlug is { } slug)
        {
            query = query.Where(p => p.Category.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
        }

        if (criteria.Text is { } text)
        {
            // Simple substring match for now; full-text / fuzzy search comes with a real database.
            query = query.Where(p =>
                p.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                p.Brand.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        var matches = query.OrderBy(p => p.Id).ToList();
        var page = matches.Skip(criteria.Skip).Take(criteria.Take).ToList();

        return Task.FromResult(new EntityPage<ProductEntity>(page, matches.Count));
    }

    public Task<ProductEntity?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(db.Products.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyDictionary<int, int>> CountByCategoryAsync(CancellationToken ct = default)
    {
        IReadOnlyDictionary<int, int> counts = db.Products
            .GroupBy(p => p.CategoryId)
            .ToDictionary(g => g.Key, g => g.Count());

        return Task.FromResult(counts);
    }
}
