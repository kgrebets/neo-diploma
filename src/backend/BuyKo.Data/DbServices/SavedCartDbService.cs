using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.DbServices;

internal sealed class SavedCartDbService(BuyKoDbContext db) : ISavedCartDbService
{
    public async Task<IReadOnlyList<SavedCartEntity>> ListAsync(int userId, CancellationToken ct = default) =>
        await WithItems()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToListAsync(ct);

    public Task<int> CountAsync(int userId, CancellationToken ct = default) =>
        db.SavedCarts.CountAsync(c => c.UserId == userId, ct);

    public async Task<IReadOnlySet<int>> ExistingProductIdsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken ct = default) =>
        (await db.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct))
        .ToHashSet();

    public async Task<SavedCartEntity> AddAsync(SavedCartEntity cart, CancellationToken ct = default)
    {
        db.SavedCarts.Add(cart);
        await db.SaveChangesAsync(ct);
        db.Entry(cart).State = EntityState.Detached;
        foreach (var item in cart.Items)
        {
            db.Entry(item).State = EntityState.Detached;
        }

        return await WithItems().SingleAsync(c => c.Id == cart.Id, ct);
    }

    public async Task<bool> DeleteAsync(int userId, int savedCartId, CancellationToken ct = default) =>
        await db.SavedCarts.Where(c => c.Id == savedCartId && c.UserId == userId).ExecuteDeleteAsync(ct) > 0;

    private IQueryable<SavedCartEntity> WithItems() =>
        db.SavedCarts
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .ThenInclude(p => p.Category);
}
