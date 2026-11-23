using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.DbServices;

internal sealed class MatchingDbService(BuyKoDbContext db) : IMatchingDbService
{
    public Task<List<OfferEntity>> GetPendingOffersAsync(CancellationToken ct = default) =>
        db.Offers
            .Where(o => o.MatchStatus == MatchStatus.Pending)
            .OrderBy(o => o.StoreId)
            .ThenBy(o => o.Id)
            .ToListAsync(ct);

    public Task<List<BrandEntity>> GetBrandsAsync(CancellationToken ct = default) =>
        db.Brands.OrderBy(b => b.Id).ToListAsync(ct);

    public Task<List<ProductEntity>> GetProductsAsync(CancellationToken ct = default) =>
        db.Products
            .Include(p => p.Brand)
            .Include(p => p.Offers)
            .AsSplitQuery()
            .OrderBy(p => p.Id)
            .ToListAsync(ct);

    public void AddProduct(ProductEntity product) => db.Products.Add(product);

    public void RemoveProduct(ProductEntity product) => db.Products.Remove(product);

    public void RemoveBrand(BrandEntity brand) => db.Brands.Remove(brand);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
