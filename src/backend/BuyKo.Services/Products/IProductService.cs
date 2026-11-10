using BuyKo.Services.Common;

namespace BuyKo.Services.Products;

public interface IProductService
{
    /// <summary>One page of products filtered by <see cref="ProductQuery"/>.</summary>
    Task<PagedResult<ProductListItemDto>> ListAsync(ProductQuery query, CancellationToken ct = default);

    /// <summary>Product page data, or null when the product does not exist.</summary>
    Task<ProductDetailsDto?> GetByIdAsync(int id, CancellationToken ct = default);
}
