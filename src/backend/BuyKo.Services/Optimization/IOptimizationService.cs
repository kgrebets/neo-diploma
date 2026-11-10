namespace BuyKo.Services.Optimization;

public interface IOptimizationService
{
    public const int MaxLines = 50;
    public const int MaxQuantity = 99;
    public const string MinTotalPrice = "minTotalPrice";
    public const string MinStores = "minStores";

    /// <summary>
    /// Builds both purchase plans for the cart. Stateless: the cart comes with the request,
    /// prices are read at the moment of the call. Lines must have distinct product ids.
    /// </summary>
    Task<CartOptimizationDto> OptimizeAsync(IReadOnlyList<CartLine> lines, CancellationToken ct = default);
}
