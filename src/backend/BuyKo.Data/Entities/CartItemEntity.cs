namespace BuyKo.Data.Entities;

/// <summary>
/// A line of a signed-in user's server-side cart. Table <c>cart_items</c>, key (user, product).
/// No prices on purpose: the server computes them when the cart is requested.
/// </summary>
public sealed class CartItemEntity
{
    public required int UserId { get; set; }

    public required int ProductId { get; set; }

    public required int Quantity { get; set; }

    public DateTimeOffset AddedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
