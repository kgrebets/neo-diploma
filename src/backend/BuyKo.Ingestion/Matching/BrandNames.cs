using BuyKo.Data.Entities;

namespace BuyKo.Ingestion.Matching;

/// <summary>
/// One brand under several names. Stores write "Purina Pro Plan" and "Pro Plan", "Клуб 4 Лапи" and "Club 4 Paws";
/// Zoolandia gives the Josera line "JosiCat" as the brand. The catalog keeps one brand: the name on the right.
/// </summary>
internal static class BrandNames
{
    /// <param name="Name">What a store writes.</param>
    /// <param name="Brand">The catalog's brand.</param>
    /// <param name="IsLine">
    /// The name is a line of the brand, not another name for it: it stays in titles as a distinctive word
    /// ("Josera JosiCat Crispy" — "JosiCat" tells it from other Josera foods).
    /// </param>
    private sealed record Alias(string Name, string Brand, bool IsLine = false);

    private static readonly Alias[] Aliases =
    [
        new("Purina Pro Plan", "Pro Plan"),
        new("Клуб 4 Лапи", "Club 4 Paws"),
        new("JosiCat", "Josera", IsLine: true),
    ];

    private static readonly Dictionary<string, string> BrandOf =
        Aliases.ToDictionary(a => MatchText.Compact(a.Name), a => a.Brand, StringComparer.Ordinal);

    /// <summary>The catalog's name for a store's brand: "Purina Pro Plan" → "Pro Plan"; other names as they are.</summary>
    public static string Canonical(string name) => BrandOf.TryGetValue(MatchText.Compact(name), out var brand) ? brand : name;

    /// <summary>
    /// How the brand may be spelled in a title, compact ("purinaproplan", "proplan"), longest first, so that
    /// "Purina Pro Plan Renal Plus" loses all three brand words, not just "Pro Plan".
    /// </summary>
    public static IReadOnlyList<string> Spellings(string brandName)
    {
        var key = MatchText.Compact(brandName);
        return Aliases
            .Where(a => !a.IsLine && MatchText.Compact(a.Brand) == key)
            .Select(a => MatchText.Compact(a.Name))
            .Append(key)
            .Where(s => s.Length > 0)
            .OrderByDescending(s => s.Length)
            .ToList();
    }

    /// <summary>
    /// Brings older brand rows in line with <see cref="Aliases"/>: the products of "Purina Pro Plan" move to "Pro Plan"
    /// (the row is renamed when "Pro Plan" does not exist yet). <see cref="CatalogTidier"/> then merges the products
    /// that turn out to be the same, which it does only within one brand.
    /// </summary>
    /// <param name="brands">All brands; the ones left without products are removed from the list and returned.</param>
    /// <param name="products">All products with their brand.</param>
    public static List<BrandEntity> Tidy(List<BrandEntity> brands, IEnumerable<ProductEntity> products)
    {
        var removed = new List<BrandEntity>();
        foreach (var alias in brands.Where(b => Canonical(b.Name) != b.Name).ToList())
        {
            var name = Canonical(alias.Name);
            var target = brands.FirstOrDefault(b => !ReferenceEquals(b, alias) && MatchText.Compact(b.Name) == MatchText.Compact(name));
            if (target is null)
            {
                alias.Name = name;
                alias.Slug = BrandEntity.SlugOf(name);
                continue;
            }

            foreach (var product in products.Where(p => ReferenceEquals(p.Brand, alias)))
            {
                product.Brand = target;
                product.BrandId = target.Id;
            }

            removed.Add(alias);
            brands.Remove(alias);
        }

        return removed;
    }
}
