using BuyKo.Data.Entities;

namespace BuyKo.Data.InMemory;

/// <summary>
/// Temporary stand-in for the real database: keeps hardcoded data in memory.
/// DB services query it the way they will later query EF Core's DbContext,
/// so moving to a real database changes only the BuyKo.Data project.
/// </summary>
internal sealed class InMemoryDatabase
{
    // Catalog data is read-only; users change at runtime (registration), so they are guarded by a lock.
    private readonly List<UserEntity> _users = [];
    private readonly Lock _usersLock = new();

    public InMemoryDatabase(
        IEnumerable<CategoryEntity> categories,
        IEnumerable<StoreEntity> stores,
        IEnumerable<ProductEntity> products,
        IEnumerable<UserEntity>? users = null)
    {
        Categories = categories.ToList();
        Stores = stores.ToList();
        Products = products.ToList();
        LinkRelations();

        foreach (var user in users ?? [])
        {
            if (!TryAddUser(user))
            {
                throw new InvalidOperationException($"Duplicate seeded user email {user.Email}.");
            }
        }
    }

    public IReadOnlyList<CategoryEntity> Categories { get; }

    public IReadOnlyList<StoreEntity> Stores { get; }

    public IReadOnlyList<ProductEntity> Products { get; }

    public UserEntity? FindUser(Func<UserEntity, bool> predicate)
    {
        lock (_usersLock)
        {
            return _users.FirstOrDefault(predicate);
        }
    }

    /// <summary>Adds the user with the next free id unless the email is taken (email check and insert are atomic).</summary>
    public bool TryAddUser(UserEntity user)
    {
        lock (_usersLock)
        {
            if (_users.Any(u => u.Email == user.Email))
            {
                return false;
            }

            user.Id = _users.Count == 0 ? 1 : _users.Max(u => u.Id) + 1;
            _users.Add(user);
            return true;
        }
    }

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
