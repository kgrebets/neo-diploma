using BuyKo.Data.Entities;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Ingestion.Matching;

/// <summary>
/// Automatic matching, version 1. For every offer waiting for matching:
/// <list type="number">
/// <item>no recognized pack size → it waits (a product needs one);</item>
/// <item>brand: the store's brand, or a known brand found in the title ("ProPlan" = "Pro Plan"); none → it waits;</item>
/// <item>candidates: products of the same brand, category and pack size (400 г = 0,4 кг) that this store does not sell yet;</item>
/// <item>the candidate with the most similar distinctive words (Jaccard ≥ <see cref="Threshold"/>) gets the offer;</item>
/// <item>otherwise the offer becomes a new product, and later offers can match it.</item>
/// </list>
/// Precision over recall: a missed match leaves two cards, a wrong one compares different goods.
/// </summary>
internal static class OfferMatcher
{
    public const double Threshold = 0.75;

    /// <param name="brands">Known brands; new ones are added to it.</param>
    /// <param name="products">Known products with brand and offers; new ones are added to it.</param>
    public static MatchingResult Match(
        IReadOnlyList<OfferEntity> pending, List<BrandEntity> brands, List<ProductEntity> products, DateTimeOffset now)
    {
        // Entities do not override Equals, so the dictionary compares references.
        var words = products.ToDictionary(p => p, Distinctive);
        var newProducts = new List<ProductEntity>();
        int matched = 0, noPackSize = 0, noBrand = 0;

        foreach (var offer in pending)
        {
            if (offer.PackSizeValue is not { } packValue || offer.PackSizeUnit is not { } packUnit)
            {
                noPackSize++;
                continue;
            }

            var brand = ResolveBrand(offer, brands);
            if (brand is null)
            {
                noBrand++;
                continue;
            }

            var pack = new PackSize(packValue, packUnit);
            var offerWords = MatchText.Distinctive(offer.Title, brand.Name);

            var best = products
                .Where(p => ReferenceEquals(p.Brand, brand) && p.CategoryId == offer.CategoryId
                    && SameAmount(new PackSize(p.PackSizeValue, p.PackSizeUnit), pack)
                    && p.Offers.All(o => o.StoreId != offer.StoreId))
                .Select(p => (Product: p, Score: MatchText.Jaccard(offerWords, words[p])))
                .Where(c => c.Score >= Threshold)
                .OrderByDescending(c => c.Score)
                .ThenBy(c => c.Product.Id == 0 ? int.MaxValue : c.Product.Id)
                .FirstOrDefault();

            if (best.Product is { } product)
            {
                Link(offer, product, (decimal)Math.Round(best.Score, 3));
                matched++;
                continue;
            }

            product = NewProduct(offer, brand, pack, offerWords, products, now);
            Link(offer, product, score: null);
            products.Add(product);
            words[product] = offerWords;
            newProducts.Add(product);
        }

        return new MatchingResult(pending.Count, matched, newProducts, noPackSize, noBrand);
    }

    /// <summary>The store's brand (new brands are created), or the longest known brand spelled in the title.</summary>
    private static BrandEntity? ResolveBrand(OfferEntity offer, List<BrandEntity> brands)
    {
        if (!string.IsNullOrWhiteSpace(offer.Brand))
        {
            var key = MatchText.Compact(offer.Brand);
            var known = brands.FirstOrDefault(b => MatchText.Compact(b.Name) == key);
            if (known is not null)
            {
                return known;
            }

            var name = string.Join(' ', offer.Brand.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            var brand = new BrandEntity { Name = name, Slug = BrandEntity.SlugOf(name) };
            brands.Add(brand);
            return brand;
        }

        var tokens = MatchText.Tokens(offer.Title);
        return brands
            .Select(b => (Brand: b, Key: MatchText.Compact(b.Name)))
            .Where(b => b.Key.Length >= 3 && MatchText.FindSpan(tokens, b.Key) is not null)
            .OrderByDescending(b => b.Key.Length)
            .Select(b => b.Brand)
            .FirstOrDefault();
    }

    private static ProductEntity NewProduct(
        OfferEntity offer, BrandEntity brand, PackSize pack, HashSet<string> words, List<ProductEntity> products, DateTimeOffset now)
    {
        // Pack sizes of one line share the key: "royal-canin-27-indoor" for 400 г, 2 кг and 10 кг.
        string? lineKey = words.Count == 0 ? null : $"{brand.Slug}-{string.Join('-', words.Order(StringComparer.Ordinal))}";
        if (lineKey is not null && products.Any(p => ReferenceEquals(p.Brand, brand) && p.LineKey == lineKey
            && SameAmount(new PackSize(p.PackSizeValue, p.PackSizeUnit), pack)))
        {
            // The same store sells two items that look the same to v1; keep both, just without a line.
            lineKey = null;
        }

        var name = PackSizeParser.TryFind(offer.Title, out var inTitle, out _, out _) && SameAmount(inTitle, pack)
            ? offer.Title
            : $"{offer.Title}, {pack}";

        return new ProductEntity
        {
            Name = name,
            Brand = brand,
            CategoryId = offer.CategoryId,
            PackSizeValue = pack.Value,
            PackSizeUnit = pack.Unit,
            ImageUrl = offer.ImageUrl,
            LineKey = lineKey,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    private static void Link(OfferEntity offer, ProductEntity product, decimal? score)
    {
        product.Offers.Add(offer);
        if (product.Id != 0)
        {
            offer.ProductId = product.Id;
        }

        offer.MatchStatus = MatchStatus.Auto;
        offer.MatchScore = score;
    }

    private static HashSet<string> Distinctive(ProductEntity product)
    {
        // A product's name is its first offer's title plus ", <pack>"; the pack is not a distinctive word.
        var suffix = $", {new PackSize(product.PackSizeValue, product.PackSizeUnit)}";
        var title = product.Name.EndsWith(suffix, StringComparison.Ordinal) ? product.Name[..^suffix.Length] : product.Name;
        return MatchText.Distinctive(title, product.Brand.Name);
    }

    /// <summary>400 г and 0,4 кг are the same amount; weight never equals volume or pieces.</summary>
    private static bool SameAmount(PackSize a, PackSize b) => Base(a) == Base(b);

    private static (string Kind, decimal Amount) Base(PackSize pack) => pack.Unit switch
    {
        PackUnit.Kg => ("g", pack.Value * 1000),
        PackUnit.G => ("g", pack.Value),
        PackUnit.L => ("ml", pack.Value * 1000),
        PackUnit.Ml => ("ml", pack.Value),
        _ => ("pcs", pack.Value),
    };
}

/// <param name="Pending">Offers that were waiting.</param>
/// <param name="Matched">Offers linked to an existing product.</param>
/// <param name="NewProducts">Products created from offers that matched nothing.</param>
/// <param name="NoPackSize">Offers still waiting: the pack size was not recognized.</param>
/// <param name="NoBrand">Offers still waiting: no brand in the store data or the title.</param>
public sealed record MatchingResult(int Pending, int Matched, IReadOnlyList<ProductEntity> NewProducts, int NoPackSize, int NoBrand)
{
    public static readonly MatchingResult Nothing = new(0, 0, [], 0, 0);
}
