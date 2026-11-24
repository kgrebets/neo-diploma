using System.Globalization;
using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Services.Optimization;

namespace BuyKo.Services.SavedCarts;

internal sealed class SavedCartService(ISavedCartDbService savedCartDb, TimeProvider time) : ISavedCartService
{
    private static readonly StringComparer ByName = StringComparer.Create(CultureInfo.GetCultureInfo("uk-UA"), ignoreCase: true);

    public async Task<IReadOnlyList<SavedCartDto>> ListAsync(int userId, CancellationToken ct = default) =>
        (await savedCartDb.ListAsync(userId, ct)).Select(ToDto).ToList();

    public async Task<SaveCartResult> SaveAsync(int userId, IReadOnlyList<CartLine> lines, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lines.Count, IOptimizationService.MaxLines);
        if (lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
        {
            throw new ArgumentException("Cart lines must have distinct product ids.", nameof(lines));
        }

        var existing = await savedCartDb.ExistingProductIdsAsync(lines.Select(l => l.ProductId).ToList(), ct);
        var known = lines.Where(l => existing.Contains(l.ProductId)).ToList();
        if (known.Count == 0)
        {
            return SaveCartResult.Failed(SaveCartError.NoKnownProducts);
        }

        if (await savedCartDb.CountAsync(userId, ct) >= ISavedCartService.MaxSavedCarts)
        {
            return SaveCartResult.Failed(SaveCartError.LimitReached);
        }

        var saved = await savedCartDb.AddAsync(
            new SavedCartEntity
            {
                UserId = userId,
                CreatedAt = time.GetUtcNow(),
                Items = known.Select(l => new SavedCartItemEntity { ProductId = l.ProductId, Quantity = l.Quantity }).ToList(),
            },
            ct);

        return SaveCartResult.Saved(ToDto(saved));
    }

    public Task<bool> DeleteAsync(int userId, int savedCartId, CancellationToken ct = default) =>
        savedCartDb.DeleteAsync(userId, savedCartId, ct);

    private static SavedCartDto ToDto(SavedCartEntity cart) => new(
        cart.Id,
        cart.CreatedAt,
        cart.Items
            .OrderBy(i => i.Product.Name, ByName)
            .ThenBy(i => i.ProductId)
            .Select(i => new SavedCartItemDto(
                i.ProductId, i.Product.Name, i.Product.ImageUrl ?? i.Product.Category.ImageUrl, i.Quantity))
            .ToList());
}
