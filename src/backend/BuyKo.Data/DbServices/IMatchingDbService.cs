using BuyKo.Data.Entities;

namespace BuyKo.Data.DbServices;

/// <summary>
/// Data for matching offers to products. Everything it returns is tracked: the matcher changes the entities
/// (links offers, creates brands and products) and <see cref="SaveChangesAsync"/> writes it all in one go.
/// </summary>
public interface IMatchingDbService
{
    /// <summary>Offers waiting for matching (<see cref="MatchStatus.Pending"/>), by store and id.</summary>
    Task<List<OfferEntity>> GetPendingOffersAsync(CancellationToken ct = default);

    Task<List<BrandEntity>> GetBrandsAsync(CancellationToken ct = default);

    /// <summary>All products with their brand and all their offers (to see which stores already have them).</summary>
    Task<List<ProductEntity>> GetProductsAsync(CancellationToken ct = default);

    /// <summary>Adds a new product, with its new brand if it has one.</summary>
    void AddProduct(ProductEntity product);

    /// <summary>Deletes a product that has given its offers to another one (merge).</summary>
    void RemoveProduct(ProductEntity product);

    /// <summary>Deletes a brand whose products have moved to another one (another name of the same brand).</summary>
    void RemoveBrand(BrandEntity brand);

    Task SaveChangesAsync(CancellationToken ct = default);
}
