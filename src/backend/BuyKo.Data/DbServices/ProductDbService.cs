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

    public Task<IReadOnlyList<ProductEntity>> SuggestAsync(string text, int take, CancellationToken ct = default)
    {
        IReadOnlyList<ProductEntity> suggestions = db.Products
            .Where(p =>
                p.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                p.Brand.Contains(text, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p =>
                p.Name.StartsWith(text, StringComparison.OrdinalIgnoreCase) ||
                p.Brand.StartsWith(text, StringComparison.OrdinalIgnoreCase))
            .ThenBy(p => p.Id)
            .Take(take)
            .ToList();

        return Task.FromResult(suggestions);
    }

    public Task<IReadOnlyList<ProductEntity>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.ToHashSet();
        IReadOnlyList<ProductEntity> products = db.Products.Where(p => wanted.Contains(p.Id)).ToList();
        return Task.FromResult(products);
    }

    public Task<IReadOnlyList<ProductEntity>> GetByLineAsync(string lineKey, CancellationToken ct = default)
    {
        IReadOnlyList<ProductEntity> variants = db.Products.Where(p => p.LineKey == lineKey).OrderBy(p => p.Id).ToList();
        return Task.FromResult(variants);
    }

    public Task<IReadOnlyList<ProductEntity>> GetByCategoryAsync(int categoryId, CancellationToken ct = default)
    {
        IReadOnlyList<ProductEntity> products = db.Products.Where(p => p.CategoryId == categoryId).OrderBy(p => p.Id).ToList();
        return Task.FromResult(products);
    }

    public Task<IReadOnlyDictionary<int, int>> CountByCategoryAsync(CancellationToken ct = default)
    {
        IReadOnlyDictionary<int, int> counts = db.Products
            .GroupBy(p => p.CategoryId)
            .ToDictionary(g => g.Key, g => g.Count());

        return Task.FromResult(counts);
    }
}
