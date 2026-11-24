using BuyKo.Data.Database;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.DbServices;

internal sealed class ProductImageDbService(BuyKoDbContext db) : IProductImageDbService
{
    public async Task<List<ProductImageCandidate>> GetProductsWithoutImageAsync(
        IReadOnlyCollection<string> storeCodes, int afterId, int limit, CancellationToken ct = default)
    {
        var codes = storeCodes.ToArray();
        var rows = await db.Products
            .AsNoTracking()
            .Where(p => p.Id > afterId && p.ImageUrl == null
                && p.Offers.Any(o => o.ImageUrl != null && codes.Contains(o.Store.Code)))
            .OrderBy(p => p.Id)
            .Take(limit)
            .Select(p => new
            {
                p.Id,
                p.CategoryId,
                Sources = p.Offers
                    .Where(o => o.ImageUrl != null && codes.Contains(o.Store.Code))
                    .Select(o => new { o.Store.Code, o.ImageUrl, o.InStock })
                    .ToList(),
            })
            .ToListAsync(ct);

        return rows
            .Select(r => new ProductImageCandidate(
                r.Id, r.CategoryId, r.Sources.Select(s => new ProductImageSource(s.Code, s.ImageUrl!, s.InStock)).ToList()))
            .ToList();
    }

    public Task SetImageAsync(int productId, string imageUrl, CancellationToken ct = default) =>
        db.Products
            .Where(p => p.Id == productId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ImageUrl, imageUrl), ct);
}
