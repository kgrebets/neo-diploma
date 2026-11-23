using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;

namespace BuyKo.Ingestion.Matching;

/// <summary>
/// One matching run over the database: brands under another name joined to the catalog's brand (<see cref="BrandNames"/>),
/// offers waiting for matching (<see cref="OfferMatcher"/>), then the whole catalog brought in line with the current rules
/// (<see cref="CatalogTidier"/>: merges, names, line keys).
/// </summary>
public sealed class OfferMatchingRunner(IMatchingDbService db, TimeProvider time)
{
    public async Task<MatchingRunResult> RunAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var pending = await db.GetPendingOffersAsync(ct);
        var brands = await db.GetBrandsAsync(ct);
        var products = await db.GetProductsAsync(ct);
        var savedKeys = products.ToDictionary(p => p, p => p.LineKey);

        // Another name of a known brand: its products join that brand, so the tidier below can merge the duplicates.
        foreach (var brand in BrandNames.Tidy(brands, products))
        {
            db.RemoveBrand(brand);
        }

        var matching = pending.Count == 0 ? MatchingResult.Nothing : OfferMatcher.Match(pending, brands, products, now);
        foreach (var product in matching.NewProducts)
        {
            db.AddProduct(product);
        }

        var tidy = CatalogTidier.Tidy(products, now);
        foreach (var product in tidy.Removed)
        {
            db.RemoveProduct(product);
        }

        // Line keys are unique per brand and pack size, and PostgreSQL checks that row by row: when two products swap
        // keys, the first update would clash. So the changed keys are cleared first and set in a second save.
        var wanted = products
            .Where(p => !savedKeys.TryGetValue(p, out var saved) || saved != p.LineKey)
            .Select(p => (Product: p, Key: p.LineKey))
            .ToList();
        foreach (var (product, _) in wanted)
        {
            product.LineKey = null;
        }

        await db.SaveChangesAsync(ct);

        if (wanted.Any(w => w.Key is not null))
        {
            foreach (var (product, key) in wanted)
            {
                product.LineKey = key;
            }

            await db.SaveChangesAsync(ct);
        }

        return new MatchingRunResult(matching, tidy.Removed.Count, tidy.Renamed);
    }
}

/// <param name="Merged">Products merged into others (and deleted).</param>
/// <param name="Renamed">Products whose name was brought in line with the naming rule.</param>
public sealed record MatchingRunResult(MatchingResult Matching, int Merged, int Renamed);
