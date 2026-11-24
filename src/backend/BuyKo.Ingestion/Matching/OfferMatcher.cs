using BuyKo.Data.Entities;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Ingestion.Matching;

/// <summary>
/// Automatic matching, version 1. For every offer waiting for matching:
/// <list type="number">
/// <item>no recognized pack size → it waits (a product needs one);</item>
/// <item>brand: the store's brand, or a known brand found in the title ("ProPlan" = "Pro Plan"); none → it waits;</item>
/// <item>candidates: products of the same brand, category and pack size (400 г = 0,4 кг) that this store does not sell yet;</item>
/// <item>the candidate whose offers' titles have the most similar distinctive words (Jaccard ≥ <see cref="Threshold"/>,
///   <see cref="MatchText.Distinctive"/>) gets the offer;</item>
/// <item>otherwise the offer becomes a new product named by <see cref="ProductNaming"/>, and later offers can match it.</item>
/// </list>
/// Comparing with the stores' titles, not with the product's name, keeps matching independent of how products are named.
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
        var words = new OfferWords();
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
            var offerWords = words.Of(offer, brand);

            var best = MatchText.Best(
                products
                    .Where(p => ReferenceEquals(p.Brand, brand) && p.CategoryId == offer.CategoryId && p.Offers.Count > 0
                        && SameAmount(new PackSize(p.PackSizeValue, p.PackSizeUnit), pack)
                        && p.Offers.All(o => o.StoreId != offer.StoreId))
                    .Select(p =>
                    {
                        var (score, flavorIgnored) = BestPair([offerWords], p.Offers.Select(o => words.Of(o, brand)));
                        return (p, score, flavorIgnored);
                    }),
                Threshold);

            if (best is { } match)
            {
                Link(offer, match.Item, (decimal)Math.Round(match.Score, 3));
                matched++;
                continue;
            }

            var product = NewProduct(offer, brand, pack, offerWords, products, now);
            Link(offer, product, score: null);
            products.Add(product);
            newProducts.Add(product);
        }

        return new MatchingResult(pending.Count, matched, newProducts, noPackSize, noBrand);
    }

    /// <summary>The store's brand (new brands are created), or the longest known brand spelled in the title.</summary>
    private static BrandEntity? ResolveBrand(OfferEntity offer, List<BrandEntity> brands)
    {
        if (!string.IsNullOrWhiteSpace(offer.Brand))
        {
            var name = BrandNames.Canonical(string.Join(' ', offer.Brand.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
            var key = MatchText.Compact(name);
            var known = brands.FirstOrDefault(b => MatchText.Compact(b.Name) == key);
            if (known is not null)
            {
                return known;
            }

            var brand = new BrandEntity { Name = name, Slug = BrandEntity.SlugOf(name) };
            brands.Add(brand);
            return brand;
        }

        // "Клуб4Лапи Преміум …" is Club 4 Paws: every spelling of a brand counts, the longest found wins.
        var tokens = MatchText.Tokens(offer.Title);
        return brands
            .SelectMany(b => BrandNames.Spellings(b.Name).Select(key => (Brand: b, Key: key)))
            .Where(b => b.Key.Length >= 3 && MatchText.FindSpan(tokens, b.Key) is not null)
            .OrderByDescending(b => b.Key.Length)
            .Select(b => b.Brand)
            .FirstOrDefault();
    }

    private static ProductEntity NewProduct(
        OfferEntity offer, BrandEntity brand, PackSize pack, HashSet<string> words, List<ProductEntity> products, DateTimeOffset now)
    {
        var lineKey = LineKey(brand, words);
        if (lineKey is not null && products.Any(p => ReferenceEquals(p.Brand, brand) && p.LineKey == lineKey
            && SameAmount(new PackSize(p.PackSizeValue, p.PackSizeUnit), pack)))
        {
            // The same store sells two items that look the same to v1; keep both, just without a line.
            lineKey = null;
        }

        return new ProductEntity
        {
            Name = ProductNaming.DisplayName(offer.Title, brand.Name, pack),
            Brand = brand,
            CategoryId = offer.CategoryId,
            PackSizeValue = pack.Value,
            PackSizeUnit = pack.Unit,
            // No ImageUrl: a product's photo is our own copy on the site (Images.ProductImageRunner), never a store link.
            LineKey = lineKey,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>The most similar pair of titles from two groups (a full match beats one that needed to ignore a flavor).</summary>
    internal static (double Score, bool FlavorIgnored) BestPair(IEnumerable<HashSet<string>> a, IEnumerable<HashSet<string>> b)
    {
        var others = b.ToList();
        return a.SelectMany(x => others.Select(y => MatchText.Similarity(x, y)))
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.FlavorIgnored)
            .FirstOrDefault();
    }

    /// <summary>Pack sizes of one line share the key: "royal-canin-indoor" for 400 г, 2 кг and 10 кг; no words — no line.</summary>
    internal static string? LineKey(BrandEntity brand, IReadOnlySet<string> words) =>
        words.Count == 0 ? null : $"{brand.Slug}-{string.Join('-', words.Order(StringComparer.Ordinal))}";

    internal static void Link(OfferEntity offer, ProductEntity product, decimal? score)
    {
        product.Offers.Add(offer);
        if (product.Id != 0)
        {
            offer.ProductId = product.Id;
        }

        offer.MatchStatus = MatchStatus.Auto;
        offer.MatchScore = score;
    }

    /// <summary>400 г and 0,4 кг are the same amount; weight never equals volume or pieces.</summary>
    internal static bool SameAmount(PackSize a, PackSize b) => Base(a) == Base(b);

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

/// <summary>Distinctive words of offer titles, computed once per offer (brand is part of the key: it is removed from the words).</summary>
internal sealed class OfferWords
{
    private readonly Dictionary<(OfferEntity, BrandEntity), HashSet<string>> _cache = [];

    public HashSet<string> Of(OfferEntity offer, BrandEntity brand)
    {
        if (!_cache.TryGetValue((offer, brand), out var words))
        {
            words = MatchText.Distinctive(offer.Title, brand.Name);
            _cache[(offer, brand)] = words;
        }

        return words;
    }
}
