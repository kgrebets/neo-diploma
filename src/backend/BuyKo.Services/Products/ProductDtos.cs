namespace BuyKo.Services.Products;

/// <summary>Pack size, e.g. { Value: 2, Unit: "kg" }. Units: kg, g, l, ml, pcs.</summary>
public sealed record PackSizeDto(decimal Value, string Unit);

/// <summary>Product card in search results and category pages.</summary>
/// <param name="MinPrice">Lowest in-stock price across stores; null when no store has it in stock.</param>
/// <param name="OffersCount">Number of stores that have the product in stock.</param>
public sealed record ProductListItemDto(
    int Id,
    string Name,
    string Brand,
    string CategorySlug,
    string ImageUrl,
    PackSizeDto PackSize,
    decimal? MinPrice,
    int OffersCount);

public sealed record CategoryRefDto(int Id, string Slug, string Name);

/// <summary>One store's offer on the product page.</summary>
/// <param name="IsBest">True for the lowest in-stock price; several offers can share it.</param>
/// <param name="UpdatedAt">When the price was last checked in the store.</param>
public sealed record OfferDto(
    int StoreId,
    string StoreName,
    decimal Price,
    decimal? OldPrice,
    bool InStock,
    string Url,
    DateTimeOffset UpdatedAt,
    bool IsBest);

/// <summary>Product page: product data plus every store's offer (in stock first, cheapest first).</summary>
public sealed record ProductDetailsDto(
    int Id,
    string Name,
    string Brand,
    CategoryRefDto Category,
    string ImageUrl,
    PackSizeDto PackSize,
    string? Description,
    IReadOnlyList<OfferDto> Offers);
