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

    /// <summary>Number of products per category id.</summary>
    Task<IReadOnlyDictionary<int, int>> CountByCategoryAsync(CancellationToken ct = default);
}
