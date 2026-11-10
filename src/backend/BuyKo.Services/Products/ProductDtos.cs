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
/// <param name="UnitPrice">Price per base unit of the product (see <see cref="ProductDetailsDto.UnitPriceBase"/>).</param>
/// <param name="IsBest">True for the lowest in-stock price; several offers can share it.</param>
/// <param name="UpdatedAt">When the price was last checked in the store.</param>
public sealed record OfferDto(
    int StoreId,
    string StoreName,
    decimal Price,
    decimal UnitPrice,
    decimal? OldPrice,
    bool InStock,
    string Url,
    DateTimeOffset UpdatedAt,
    bool IsBest);

public sealed record ProductAttributeDto(string Name, string Value);

/// <summary>Another pack size of the same product line (the current product is included).</summary>
public sealed record ProductVariantDto(int Id, PackSizeDto PackSize, decimal? MinPrice, bool IsCurrent);

/// <summary>Product page: product data, pack-size variants and every store's offer (in stock first, cheapest first).</summary>
/// <param name="MinPrice">Lowest in-stock price; null when no store has it in stock.</param>
/// <param name="MaxPrice">Highest in-stock price; null when no store has it in stock.</param>
/// <param name="UnitPriceBase">Base unit of <see cref="OfferDto.UnitPrice"/>: "kg", "l" or "pcs".</param>
/// <param name="Variants">Pack sizes of the line, smallest first; empty when the product has no variants.</param>
public sealed record ProductDetailsDto(
    int Id,
    string Name,
    string Brand,
    CategoryRefDto Category,
    string ImageUrl,
    PackSizeDto PackSize,
    string? Description,
    decimal? MinPrice,
    decimal? MaxPrice,
    string UnitPriceBase,
    IReadOnlyList<ProductAttributeDto> Attributes,
    IReadOnlyList<ProductVariantDto> Variants,
    IReadOnlyList<OfferDto> Offers);
