using BuyKo.Data.Entities;

namespace BuyKo.Data.InMemory;

/// <summary>
/// Temporary stand-in for the real database: keeps hardcoded data in memory.
/// DB services query it the way they will later query EF Core's DbContext,
/// so moving to a real database changes only the BuyKo.Data project.
/// </summary>
internal sealed class InMemoryDatabase
{
    public InMemoryDatabase(
        IEnumerable<CategoryEntity> categories,
        IEnumerable<StoreEntity> stores,
        IEnumerable<ProductEntity> products)
    {
        Categories = categories.ToList();
        Stores = stores.ToList();
        Products = products.ToList();
        LinkRelations();
    }

    public IReadOnlyList<CategoryEntity> Categories { get; }

    public IReadOnlyList<StoreEntity> Stores { get; }

    public IReadOnlyList<ProductEntity> Products { get; }

    /// <summary>Fills navigation properties from foreign keys, like EF Core's relationship fix-up.</summary>
    private void LinkRelations()
    {
        var categoriesById = Categories.ToDictionary(c => c.Id);
        var storesById = Stores.ToDictionary(s => s.Id);
        var nextOfferId = 1;

        foreach (var product in Products)
        {
            product.Category = categoriesById.TryGetValue(product.CategoryId, out var category)
                ? category
                : throw new InvalidOperationException(
                    $"Product {product.Id} refers to unknown category {product.CategoryId}.");

            foreach (var offer in product.Offers)
            {
                offer.Id = nextOfferId++;
                offer.ProductId = product.Id;
                offer.Store = storesById.TryGetValue(offer.StoreId, out var store)
                    ? store
                    : throw new InvalidOperationException(
                        $"An offer of product {product.Id} refers to unknown store {offer.StoreId}.");
            }
        }
    }
}
