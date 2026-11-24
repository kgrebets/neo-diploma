namespace BuyKo.Data.DbServices;

/// <summary>What the worker's photo step reads and writes: products still without a photo and the stores' photos of them.</summary>
public interface IProductImageDbService
{
    /// <summary>
    /// Products without <see cref="Entities.ProductEntity.ImageUrl"/> that have at least one offer with a photo from one of
    /// <paramref name="storeCodes"/>, with ids above <paramref name="afterId"/>, oldest first, at most
    /// <paramref name="limit"/>. Each comes with those photos.
    /// </summary>
    Task<List<ProductImageCandidate>> GetProductsWithoutImageAsync(
        IReadOnlyCollection<string> storeCodes, int afterId, int limit, CancellationToken ct = default);

    /// <summary>Sets the product's photo (a path on the BuyKo site) and saves it right away.</summary>
    Task SetImageAsync(int productId, string imageUrl, CancellationToken ct = default);
}

/// <param name="Sources">The stores' photos of this product, in no particular order.</param>
public sealed record ProductImageCandidate(int ProductId, int CategoryId, IReadOnlyList<ProductImageSource> Sources);

/// <param name="StoreCode">The store's config id, e.g. "masterzoo".</param>
/// <param name="Url">Absolute URL of the photo in the store.</param>
public sealed record ProductImageSource(string StoreCode, string Url, bool InStock);
