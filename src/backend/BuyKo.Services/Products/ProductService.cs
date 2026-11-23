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
        if (product is null)
        {
            return null;
        }

        var variants = product.LineKey is { } lineKey ? await productDb.GetByLineAsync(lineKey, ct) : [];
        return ToDetails(product, variants);
    }

    public async Task<IReadOnlyList<ProductListItemDto>?> GetSimilarAsync(int id, int limit = IProductService.DefaultSimilarLimit, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, IProductService.MaxSimilarLimit);

        var product = await productDb.GetByIdAsync(id, ct);
        if (product is null)
        {
            return null;
        }

        var price = BestPrice(product);
        var candidates = await productDb.GetByCategoryAsync(product.CategoryId, ct);

        // Same category, not the product itself and not its other pack sizes (those are shown as variants).
        // Available products first, then the closest in price.
        return candidates
            .Where(p => p.Id != product.Id && (product.LineKey is null || p.LineKey != product.LineKey))
            .Select(p => (Product: p, Price: BestPrice(p)))
            .OrderBy(x => x.Price is null)
            .ThenBy(x => price is null || x.Price is null ? 0 : Math.Abs(x.Price.Value - price.Value))
            .ThenBy(x => x.Product.Id)
            .Take(limit)
            .Select(x => ToListItem(x.Product))
            .ToList();
    }

    private static ProductListItemDto ToListItem(ProductEntity product) => new(
        product.Id,
        product.Name,
        product.Brand.Name,
        product.Category.Slug,
        ImageOf(product),
        PackSizeOf(product),
        MinPrice: BestPrice(product),
        OffersCount: product.Offers.Count(o => o.InStock));

    private static ProductDetailsDto ToDetails(ProductEntity product, IReadOnlyList<ProductEntity> variants)
    {
        var bestPrice = BestPrice(product);
        var inStockPrices = product.Offers.Where(o => o.InStock).Select(o => o.Price).ToList();

        // Only what can be bought now: an offer that is out of stock has nothing to compare.
        var offers = product.Offers
            .Where(o => o.InStock)
            .OrderBy(o => o.Price)
            .ThenBy(o => o.Store.Name, StringComparer.Ordinal)
            .Select(o => new OfferDto(
                o.StoreId,
                o.Store.Name,
                o.Price,
                UnitPrice.PerBaseUnit(o.Price, product.PackSizeValue, product.PackSizeUnit),
                o.OldPrice,
                o.InStock,
                o.Url,
                o.LastSeenAt,
                IsBest: o.InStock && o.Price == bestPrice))
            .ToList();

        // Pack sizes nobody has in stock are left out (a promo pack a store sold out); the current one always stays.
        // Only the current one left — no switcher at all.
        var available = variants.Where(v => v.Id == product.Id || BestPrice(v) is not null).ToList();
        var variantDtos = (available.Count > 1 ? available : [])
            .OrderBy(v => UnitPrice.InBaseUnits(v.PackSizeValue, v.PackSizeUnit))
            .Select(v => new ProductVariantDto(v.Id, PackSizeOf(v), BestPrice(v), IsCurrent: v.Id == product.Id))
            .ToList();

        return new ProductDetailsDto(
            product.Id,
            product.Name,
            product.Brand.Name,
            new CategoryRefDto(product.Category.Id, product.Category.Slug, product.Category.Name),
            ImageOf(product),
            PackSizeOf(product),
            product.Description,
            MinPrice: inStockPrices.Count > 0 ? inStockPrices.Min() : null,
            MaxPrice: inStockPrices.Count > 0 ? inStockPrices.Max() : null,
            UnitPriceBase: UnitPrice.BaseUnit(product.PackSizeUnit),
            product.Attributes.Select(a => new ProductAttributeDto(a.Name, a.Value)).ToList(),
            variantDtos,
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
