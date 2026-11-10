using BuyKo.Services.Products;

namespace BuyKo.Services.Optimization;

/// <summary>A cart line sent by the client: only what and how many.</summary>
public sealed record CartLine(int ProductId, int Quantity);

/// <summary>Result of POST /api/v1/optimize: both purchase plans plus everything the cart page shows.</summary>
/// <param name="Items">Products that can be bought, with every store's offer (for "in other stores").</param>
/// <param name="Plans">One plan per strategy: <c>minTotalPrice</c> and <c>minStores</c>.</param>
/// <param name="MaxTotal">Cost at the highest in-stock prices: baseline for "your savings".</param>
/// <param name="BestSingleStoreTotal">Cheapest way to buy everything in one store; null when no store has all items.</param>
/// <param name="Unavailable">Lines left out of the plans: not sold anywhere right now, or no longer in the catalog.</param>
public sealed record CartOptimizationDto(
    string Currency,
    IReadOnlyList<CartItemDto> Items,
    IReadOnlyList<CartPlanDto> Plans,
    decimal MaxTotal,
    decimal? BestSingleStoreTotal,
    IReadOnlyList<UnavailableCartItemDto> Unavailable);

public sealed record CartItemDto(
    int ProductId,
    string Name,
    string CategoryName,
    string ImageUrl,
    PackSizeDto PackSize,
    int Quantity,
    IReadOnlyList<CartOfferDto> Offers);

public sealed record CartOfferDto(int StoreId, string StoreName, decimal Price, bool InStock, string Url);

/// <param name="Strategy"><c>minTotalPrice</c> or <c>minStores</c>.</param>
/// <param name="Stores">Purchases grouped by store, the largest subtotal first.</param>
public sealed record CartPlanDto(string Strategy, decimal Total, int StoresCount, IReadOnlyList<CartStoreGroupDto> Stores);

/// <param name="Units">Number of packs bought in this store.</param>
public sealed record CartStoreGroupDto(
    int StoreId,
    string StoreName,
    string WebsiteUrl,
    decimal Subtotal,
    int Units,
    IReadOnlyList<CartPlanLineDto> Lines);

/// <param name="Url">The product page in this store.</param>
public sealed record CartPlanLineDto(int ProductId, int Quantity, decimal UnitPrice, decimal LineTotal, string Url);

/// <param name="Name">Null when the product is no longer in the catalog.</param>
/// <param name="Reason"><c>noOffers</c> (no store has it in stock) or <c>notFound</c> (not in the catalog).</param>
public sealed record UnavailableCartItemDto(int ProductId, string? Name, string? ImageUrl, int Quantity, string Reason);
