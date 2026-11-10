using BuyKo.Services.Common;

namespace BuyKo.Services.Products;

public interface IProductService
{
    public const int DefaultSimilarLimit = 4;
    public const int MaxSimilarLimit = 12;

    /// <summary>One page of products filtered by <see cref="ProductQuery"/>.</summary>
    Task<PagedResult<ProductListItemDto>> ListAsync(ProductQuery query, CancellationToken ct = default);

    /// <summary>Product page data, or null when the product does not exist.</summary>
    Task<ProductDetailsDto?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// Alternatives for the product page: other products of the same category (excluding the product's own
    /// pack-size variants), available ones first, closest in price first. Null when the product does not exist.
    /// </summary>
    Task<IReadOnlyList<ProductListItemDto>?> GetSimilarAsync(int id, int limit = DefaultSimilarLimit, CancellationToken ct = default);
}
