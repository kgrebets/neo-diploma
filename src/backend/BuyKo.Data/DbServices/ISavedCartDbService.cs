using BuyKo.Data.Entities;

namespace BuyKo.Data.DbServices;

public interface ISavedCartDbService
{
    /// <summary>The user's saved carts, newest first, with items, their products and the products' categories.</summary>
    Task<IReadOnlyList<SavedCartEntity>> ListAsync(int userId, CancellationToken ct = default);

    Task<int> CountAsync(int userId, CancellationToken ct = default);

    /// <summary>Which of the given product ids exist in the catalog.</summary>
    Task<IReadOnlySet<int>> ExistingProductIdsAsync(IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    /// <summary>Saves the cart with its items and returns it reloaded like <see cref="ListAsync"/>.</summary>
    Task<SavedCartEntity> AddAsync(SavedCartEntity cart, CancellationToken ct = default);

    /// <summary>Deletes the user's cart; false when there is no such cart or it belongs to someone else.</summary>
    Task<bool> DeleteAsync(int userId, int savedCartId, CancellationToken ct = default);
}
