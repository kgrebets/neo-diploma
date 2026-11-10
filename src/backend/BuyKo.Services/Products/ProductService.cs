using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Services.Common;

namespace BuyKo.Services.Products;

internal sealed class ProductService(IProductDbService productDb) : IProductService
{
    public async Task<PagedResult<ProductListItemDto>> ListAsync(ProductQuery query, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(query.Page, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(query.Page, ProductQuery.MaxPage);
        ArgumentOutOfRangeException.ThrowIfLessThan(query.Limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(query.Limit, ProductQuery.MaxLimit);

        var criteria = new ProductSearchCriteria(
            Text: NullIfBlank(query.Q),
            CategorySlug: NullIfBlank(query.Category),
            Skip: (query.Page - 1) * query.Limit,
            Take: query.Limit);

        var page = await productDb.SearchAsync(criteria, ct);

        return new PagedResult<ProductListItemDto>(
            page.Items.Select(ToListItem).ToList(),
            query.Page,
            query.Limit,
            page.TotalCount);
    }

    public async Task<ProductDetailsDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await productDb.GetByIdAsync(id, ct);
        return product is null ? null : ToDetails(product);
    }

    private static ProductListItemDto ToListItem(ProductEntity product) => new(
        product.Id,
        product.Name,
        product.Brand,
        product.Category.Slug,
        ImageOf(product),
        PackSizeOf(product),
        MinPrice: BestPrice(product),
        OffersCount: product.Offers.Count(o => o.InStock));

    private static ProductDetailsDto ToDetails(ProductEntity product)
    {
        var bestPrice = BestPrice(product);

        var offers = product.Offers
            .OrderByDescending(o => o.InStock)
            .ThenBy(o => o.Price)
            .ThenBy(o => o.Store.Name, StringComparer.Ordinal)
            .Select(o => new OfferDto(
                o.StoreId,
                o.Store.Name,
                o.Price,
                o.OldPrice,
                o.InStock,
                o.Url,
                o.UpdatedAt,
                IsBest: o.InStock && o.Price == bestPrice))
            .ToList();

        return new ProductDetailsDto(
            product.Id,
            product.Name,
            product.Brand,
            new CategoryRefDto(product.Category.Id, product.Category.Slug, product.Category.Name),
            ImageOf(product),
            PackSizeOf(product),
            product.Description,
            offers);
    }

    /// <summary>Lowest in-stock price. Out-of-stock offers never count (project overview, section 7.3).</summary>
    private static decimal? BestPrice(ProductEntity product) =>
        product.Offers.Where(o => o.InStock).Select(o => (decimal?)o.Price).Min();

    // Products have no photos of their own yet, so the category image stands in.
    private static string ImageOf(ProductEntity product) => product.ImageUrl ?? product.Category.ImageUrl;

    private static PackSizeDto PackSizeOf(ProductEntity product) =>
        new(product.PackSizeValue, product.PackSizeUnit.ToString().ToLowerInvariant());

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
