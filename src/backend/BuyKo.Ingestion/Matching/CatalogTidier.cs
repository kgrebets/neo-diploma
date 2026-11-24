using BuyKo.Data.Entities;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Ingestion.Matching;

/// <summary>
/// Keeps automatically matched products in line with the current rules, after every matching run:
/// <list type="number">
/// <item><b>merge</b>: two products of the same brand, category and amount, sold by different stores, whose offers'
///   titles are similar enough (<see cref="OfferMatcher.Threshold"/>) become one — the older product keeps its id
///   (it may be in shoppers' carts), the newer one gives it its offers and goes;</item>
/// <item><b>name</b>: <see cref="ProductNaming.DisplayName"/> from the best title of its offers;</item>
/// <item><b>line</b>: the line key from that title, unique per brand and amount.</item>
/// </list>
/// Products with an offer a person has confirmed are left alone.
/// </summary>
internal static class CatalogTidier
{
    /// <param name="products">Products with brand and offers; merged ones are removed from the list.</param>
    public static TidyResult Tidy(List<ProductEntity> products, DateTimeOffset now)
    {
        var words = new OfferWords();
        var removed = Merge(products, words);
        foreach (var product in removed)
        {
            products.Remove(product);
        }

        var renamed = 0;
        var keys = new HashSet<(BrandEntity, string, string, decimal)>();
        foreach (var product in products.OrderBy(p => p.Id == 0 ? int.MaxValue : p.Id))
        {
            if (!IsAutomatic(product) || ProductNaming.ChooseTitle(product.Offers) is not { } title)
            {
                continue;
            }

            var pack = new PackSize(product.PackSizeValue, product.PackSizeUnit);
            var name = ProductNaming.DisplayName(title, product.Brand.Name, pack);
            if (name != product.Name)
            {
                product.Name = name;
                product.UpdatedAt = now;
                renamed++;
            }

            // The first product of a key keeps it; a later one with the same key and amount stays without a line.
            var lineKey = OfferMatcher.LineKey(product.Brand, MatchText.Distinctive(title, product.Brand.Name));
            var amount = Amount(pack);
            product.LineKey = lineKey is not null && keys.Add((product.Brand, lineKey, amount.Kind, amount.Value)) ? lineKey : null;
        }

        return new TidyResult(removed, renamed);
    }

    private static List<ProductEntity> Merge(List<ProductEntity> products, OfferWords words)
    {
        var survivors = new List<ProductEntity>();
        var removed = new List<ProductEntity>();

        foreach (var product in products.OrderBy(p => p.Id == 0 ? int.MaxValue : p.Id))
        {
            if (product.Offers.Count == 0 || !IsAutomatic(product))
            {
                survivors.Add(product);
                continue;
            }

            var target = MatchText.Best(
                survivors
                    .Where(s => ReferenceEquals(s.Brand, product.Brand) && s.CategoryId == product.CategoryId && s.Offers.Count > 0
                        && OfferMatcher.SameAmount(new PackSize(s.PackSizeValue, s.PackSizeUnit), new PackSize(product.PackSizeValue, product.PackSizeUnit))
                        && !s.Offers.Any(a => product.Offers.Any(b => a.StoreId == b.StoreId)))
                    .Select(s =>
                    {
                        var (score, flavorIgnored) = OfferMatcher.BestPair(
                            s.Offers.Select(o => words.Of(o, s.Brand)), product.Offers.Select(o => words.Of(o, product.Brand)));
                        return (s, score, flavorIgnored);
                    }),
                OfferMatcher.Threshold);

            if (target is not { } into)
            {
                survivors.Add(product);
                continue;
            }

            foreach (var offer in product.Offers.ToList())
            {
                product.Offers.Remove(offer);
                OfferMatcher.Link(offer, into.Item, (decimal)Math.Round(into.Score, 3));
            }

            // The photo file stays where it is: the survivor takes over its path instead of downloading it again.
            into.Item.ImageUrl ??= product.ImageUrl;
            removed.Add(product);
        }

        return removed;
    }

    private static bool IsAutomatic(ProductEntity product) => product.Offers.All(o => o.MatchStatus == MatchStatus.Auto);

    private static (string Kind, decimal Value) Amount(PackSize pack) => pack.Unit switch
    {
        PackUnit.Kg => ("g", pack.Value * 1000),
        PackUnit.G => ("g", pack.Value),
        PackUnit.L => ("ml", pack.Value * 1000),
        PackUnit.Ml => ("ml", pack.Value),
        _ => ("pcs", pack.Value),
    };
}

/// <param name="Removed">Products merged into others; they have no offers left and should be deleted.</param>
/// <param name="Renamed">Products whose name changed.</param>
public sealed record TidyResult(IReadOnlyList<ProductEntity> Removed, int Renamed);
