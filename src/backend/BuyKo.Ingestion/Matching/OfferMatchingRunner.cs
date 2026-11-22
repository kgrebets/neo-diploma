using BuyKo.Data.DbServices;

namespace BuyKo.Ingestion.Matching;

/// <summary>Matches every offer waiting in the database (<see cref="OfferMatcher"/>) and saves the result in one go.</summary>
public sealed class OfferMatchingRunner(IMatchingDbService db, TimeProvider time)
{
    public async Task<MatchingResult> RunAsync(CancellationToken ct)
    {
        var pending = await db.GetPendingOffersAsync(ct);
        if (pending.Count == 0)
        {
            return MatchingResult.Nothing;
        }

        var brands = await db.GetBrandsAsync(ct);
        var products = await db.GetProductsAsync(ct);

        var result = OfferMatcher.Match(pending, brands, products, time.GetUtcNow());
        foreach (var product in result.NewProducts)
        {
            db.AddProduct(product);
        }

        await db.SaveChangesAsync(ct);
        return result;
    }
}
