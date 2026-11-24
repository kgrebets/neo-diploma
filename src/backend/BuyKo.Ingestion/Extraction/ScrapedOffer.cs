using BuyKo.Ingestion.Parsing;

namespace BuyKo.Ingestion.Extraction;

/// <summary>
/// One pack size of a product as a store sells it right now. Raw store data: not matched to BuyKo products yet.
/// </summary>
/// <param name="ProductId">Store's own product id, if the config maps one.</param>
/// <param name="VariantId">Store's own id of this pack size.</param>
/// <param name="PackSizeText">The label as the store writes it, e.g. "400 грамм".</param>
/// <param name="PackSize">Parsed <see cref="PackSizeText"/>; null when the label is not recognized.</param>
/// <param name="Price">Current price in hryvnias; null when it could not be read.</param>
/// <param name="OldPrice">Price before discount, only when it is higher than <see cref="Price"/>.</param>
/// <param name="ImageUrl">The store's product photo, when the config maps one (<see cref="Configuration.ProductFieldsConfig.Image"/>).</param>
public sealed record ScrapedOffer(
    string StoreId,
    string StoreName,
    string? ProductId,
    string? VariantId,
    string Name,
    string? Brand,
    Uri? Url,
    string? PackSizeText,
    PackSize? PackSize,
    decimal? Price,
    decimal? OldPrice,
    bool InStock,
    Uri? ImageUrl = null);

/// <summary>What one catalog page contained.</summary>
/// <param name="ProductIds">Store ids of the products on the page (to notice a page that repeats the previous one).</param>
/// <param name="LastPage">Known from the page itself when the config maps total items and page size.</param>
public sealed record ExtractedPage(IReadOnlyList<ScrapedOffer> Offers, IReadOnlyList<string> ProductIds, int ProductCount, int? LastPage);
