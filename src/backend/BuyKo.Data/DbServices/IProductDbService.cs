using BuyKo.Data.Entities;

namespace BuyKo.Data.DbServices;

public interface IProductDbService
{
    /// <summary>
    /// Products matching <paramref name="criteria"/>, ordered by id, with category,
    /// offers and offer stores loaded.
    /// </summary>
    Task<EntityPage<ProductEntity>> SearchAsync(ProductSearchCriteria criteria, CancellationToken ct = default);

    /// <summary>Product with category, offers and offer stores loaded, or null when not found.</summary>
    Task<ProductEntity?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// Up to <paramref name="take"/> products whose name or brand contains <paramref name="text"/>
    /// (case-insensitive) for search suggestions: name/brand prefix matches first, then by id.
    /// Offers are loaded so callers can compute prices.
    /// </summary>
    Task<IReadOnlyList<ProductEntity>> SuggestAsync(string text, int take, CancellationToken ct = default);

    /// <summary>Products with the given ids (with category, offers and offer stores); unknown ids are skipped.</summary>
    Task<IReadOnlyList<ProductEntity>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>All pack-size variants of a product line (with offers), ordered by id.</summary>
    Task<IReadOnlyList<ProductEntity>> GetByLineAsync(string lineKey, CancellationToken ct = default);

    /// <summary>All products of a category (with offers), ordered by id.</summary>
    Task<IReadOnlyList<ProductEntity>> GetByCategoryAsync(int categoryId, CancellationToken ct = default);

    /// <summary>Number of products per category id.</summary>
    Task<IReadOnlyDictionary<int, int>> CountByCategoryAsync(CancellationToken ct = default);
}
