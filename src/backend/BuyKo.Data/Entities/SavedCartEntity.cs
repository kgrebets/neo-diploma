namespace BuyKo.Data.Entities;

/// <summary>
/// A snapshot of a signed-in user's cart, saved on request. Table <c>saved_carts</c>.
/// No name: the UI shows <see cref="CreatedAt"/>. No prices: the server computes them when the cart is used.
/// </summary>
public sealed class SavedCartEntity
{
    public int Id { get; set; }

    public required int UserId { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }

    public List<SavedCartItemEntity> Items { get; set; } = [];
}

/// <summary>A product line of a saved cart. Table <c>saved_cart_items</c>, key (saved cart, product).</summary>
public sealed class SavedCartItemEntity
{
    public int SavedCartId { get; set; }

    public required int ProductId { get; set; }

    public required int Quantity { get; set; }

    public ProductEntity Product { get; set; } = null!;
}
