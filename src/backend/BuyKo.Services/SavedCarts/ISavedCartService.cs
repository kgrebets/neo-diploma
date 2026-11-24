using BuyKo.Services.Optimization;

namespace BuyKo.Services.SavedCarts;

/// <summary>Snapshots of a signed-in user's cart, kept on the server (docs/api.md → «Збережені кошики»).</summary>
public interface ISavedCartService
{
    public const int MaxSavedCarts = 50;

    /// <summary>The user's saved carts, newest first; items ordered by product name.</summary>
    Task<IReadOnlyList<SavedCartDto>> ListAsync(int userId, CancellationToken ct = default);

    /// <summary>
    /// Saves the cart as it is now. Products missing from the catalog are skipped.
    /// Lines must have distinct product ids (the controller validates it).
    /// </summary>
    Task<SaveCartResult> SaveAsync(int userId, IReadOnlyList<CartLine> lines, CancellationToken ct = default);

    /// <summary>False when the user has no such cart.</summary>
    Task<bool> DeleteAsync(int userId, int savedCartId, CancellationToken ct = default);
}
