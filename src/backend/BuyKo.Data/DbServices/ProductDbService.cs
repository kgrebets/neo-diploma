using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.DbServices;

internal sealed class ProductDbService(BuyKoDbContext db) : IProductDbService
{
    private const string LikeEscape = "\\";

    public async Task<EntityPage<ProductEntity>> SearchAsync(ProductSearchCriteria criteria, CancellationToken ct = default)
    {
        var query = db.Products.AsQueryable();

        if (criteria.CategorySlug is { } slug)
        {
            var lowerSlug = slug.ToLowerInvariant();
            query = query.Where(p => p.Category.Slug.ToLower() == lowerSlug);
        }

        if (criteria.Text is { } text)
        {
            // Substring match, case-insensitive; fuzzy search (pg_trgm) is a separate step of M3.
            var pattern = $"%{EscapeLike(text)}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, pattern, LikeEscape) || EF.Functions.ILike(p.Brand.Name, pattern, LikeEscape));
        }

        var total = await query.CountAsync(ct);
        var page = await WithDetails(query)
            .OrderBy(p => p.Id)
            .Skip(criteria.Skip)
            .Take(criteria.Take)
            .ToListAsync(ct);

        return new EntityPage<ProductEntity>(page, total);
    }

    public Task<ProductEntity?> GetByIdAsync(int id, CancellationToken ct = default) =>
        WithDetails(db.Products).FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<ProductEntity>> SuggestAsync(string text, int take, CancellationToken ct = default)
    {
        var contains = $"%{EscapeLike(text)}%";
        var prefix = $"{EscapeLike(text)}%";

        return await WithDetails(db.Products)
            .Where(p => EF.Functions.ILike(p.Name, contains, LikeEscape) || EF.Functions.ILike(p.Brand.Name, contains, LikeEscape))
            .OrderByDescending(p => EF.Functions.ILike(p.Name, prefix, LikeEscape) || EF.Functions.ILike(p.Brand.Name, prefix, LikeEscape))
            .ThenBy(p => p.Id)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ProductEntity>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.Distinct().ToArray();
        return await WithDetails(db.Products).Where(p => wanted.Contains(p.Id)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ProductEntity>> GetByLineAsync(string lineKey, CancellationToken ct = default) =>
        await WithDetails(db.Products).Where(p => p.LineKey == lineKey).OrderBy(p => p.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<ProductEntity>> GetByCategoryAsync(int categoryId, CancellationToken ct = default) =>
        await WithDetails(db.Products).Where(p => p.CategoryId == categoryId).OrderBy(p => p.Id).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, int>> CountByCategoryAsync(CancellationToken ct = default) =>
        await db.Products
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, ct);

    /// <summary>
    /// Read-only products with category, brand and their current offers with stores. Current offers are matched
    /// (<see cref="MatchStatus.Auto"/> or <see cref="MatchStatus.Confirmed"/>) and were seen in the store's last
    /// successful import; out-of-stock ones are included, the services decide what to do with them.
    /// </summary>
    private static IQueryable<ProductEntity> WithDetails(IQueryable<ProductEntity> products) =>
        products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.Offers.Where(o =>
                (o.MatchStatus == MatchStatus.Auto || o.MatchStatus == MatchStatus.Confirmed)
                && (o.Store.LastSyncAt == null || o.LastSeenAt >= o.Store.LastSyncAt)))
            .ThenInclude(o => o.Store);

    /// <summary>The user's text is literal: '%', '_' and '\' lose their LIKE meaning.</summary>
    private static string EscapeLike(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
