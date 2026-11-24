namespace BuyKo.Services.SavedCarts;

/// <summary>A saved cart: no name (the UI shows <paramref name="CreatedAt"/>) and no prices.</summary>
public sealed record SavedCartDto(int Id, DateTimeOffset CreatedAt, IReadOnlyList<SavedCartItemDto> Items);

/// <param name="ImageUrl">Product photo, or the category picture while there is none (as in the catalog).</param>
public sealed record SavedCartItemDto(int ProductId, string Name, string ImageUrl, int Quantity);

public enum SaveCartError
{
    /// <summary>None of the cart's products is in the catalog.</summary>
    NoKnownProducts,

    /// <summary>The user already has <see cref="ISavedCartService.MaxSavedCarts"/> saved carts.</summary>
    LimitReached,
}

/// <summary>Outcome of saving a cart: the saved cart, or why it was not saved.</summary>
public sealed record SaveCartResult(SavedCartDto? Cart, SaveCartError? Error)
{
    public static SaveCartResult Saved(SavedCartDto cart) => new(cart, null);

    public static SaveCartResult Failed(SaveCartError error) => new(null, error);
}
