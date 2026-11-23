using System.Text;

namespace BuyKo.Ingestion.Matching;

/// <summary>
/// Text normalization for matching: tokens of a product name without the brand and generic words, with words that
/// stores spell differently brought to one form ("кошенят" = "kitten", "індичкою" = "turkey", "Sterilized" = "Sterilised").
/// </summary>
internal static class MatchText
{
    /// <summary>
    /// Words every dry-food title has ("Сухий корм для котів", "корм сухий д/котів"), connectors and the default
    /// audience ("adult": a kitten or senior food says so with its own word).
    /// What tells products apart stays: line, age ("kitten"), flavor, numbers.
    /// </summary>
    private static readonly HashSet<string> GenericWords = new(StringComparer.Ordinal)
    {
        "сухий", "сухого", "сухой", "корм", "корми", "корму", "для", "д", "котів", "кішок", "кішки", "кота", "котам",
        "кошек", "котов", "дорослих", "взрослых", "повнораціонний", "з", "із", "зі", "та", "і", "й", "в", "у",
        "cat", "cats", "dry", "food", "for", "with", "and", "adult",
    };

    /// <summary>Whole English words with another spelling or a Ukrainian twin.</summary>
    private static readonly Dictionary<string, string> SameWords = new(StringComparer.Ordinal)
    {
        ["sterilized"] = "sterilised", ["neutered"] = "sterilised", ["kittens"] = "kitten",
        ["blueberries"] = "blueberry", ["cranberries"] = "cranberry", ["oat"] = "oats",
        // РОСТ: "Клуб4Лапи Преміум" = "Club 4 Paws Premium".
        ["преміум"] = "premium",
        // Whole words only: the stem "біл" would also catch "білок" (protein).
        ["біла"] = "white", ["білої"] = "white", ["білою"] = "white", ["білий"] = "white", ["білого"] = "white",
    };

    /// <summary>Canonical flavor and ingredient words (see <see cref="Similarity"/>).</summary>
    private static readonly HashSet<string> Flavors = new(StringComparer.Ordinal)
    {
        "chicken", "turkey", "salmon", "duck", "lamb", "rabbit", "beef", "tuna", "veal", "pork", "quail", "venison",
        "trout", "cod", "boar", "pheasant", "herring", "fish", "white", "krill", "pomegranate", "blueberry", "pumpkin",
        "cranberry", "oats",
    };

    /// <summary>
    /// Ukrainian stems (any ending: "курка", "куркою", "курячий") → the English word. Ages, conditions and flavors,
    /// because MasterZoo writes "Сухий корм для кошенят … - індичка" where PetHouse writes "… Kitten Turkey".
    /// </summary>
    private static readonly (string Stem, string Word)[] Stems =
    [
        ("кошен", "kitten"), ("стерил", "sterilised"), ("стерел", "sterilised"), ("серил", "sterilised"),
        ("курк", "chicken"), ("курят", "chicken"), ("курин", "chicken"), ("курч", "chicken"),
        ("індич", "turkey"), ("лосос", "salmon"), ("качк", "duck"), ("качин", "duck"), ("ягн", "lamb"), ("ягнят", "lamb"),
        ("кролик", "rabbit"), ("ялович", "beef"), ("тунц", "tuna"), ("тунец", "tuna"), ("телят", "veal"),
        ("гранат", "pomegranate"), ("чорниц", "blueberry"), ("свинин", "pork"), ("перепел", "quail"),
        ("гарбуз", "pumpkin"), ("журавлин", "cranberry"), ("оленин", "venison"), ("форел", "trout"), ("тріск", "cod"),
        ("кабан", "boar"), ("фазан", "pheasant"), ("оселед", "herring"), ("риб", "fish"), ("овес", "oats"), ("вівс", "oats"),
        ("крил", "krill"),
    ];

    /// <summary>
    /// Words a brand's stores add or leave out at will. Royal Canin: the "Regular" range, "Care" and "Mother &amp;"
    /// ("Hair &amp; Skin Care" = "HAIR&amp;SKIN", "Mother &amp; Babycat" = "BABYCAT"), and the protein share 20–40
    /// ("Sterilised 37" = "STERILISED"; ages like "7+" and "11+" stay, so "Sterilised 7+" is still another food).
    /// </summary>
    private static readonly Dictionary<string, (HashSet<string> Words, (int From, int To)? Numbers)> BrandNoise =
        new(StringComparer.Ordinal)
        {
            ["royalcanin"] = (new HashSet<string>(StringComparer.Ordinal) { "regular", "care", "mother" }, (20, 40)),
        };

    /// <summary>One form for words stores spell differently; other tokens are returned as they are.</summary>
    public static string Canonical(string token)
    {
        if (SameWords.TryGetValue(token, out var same))
        {
            return same;
        }

        foreach (var (stem, word) in Stems)
        {
            if (token.StartsWith(stem, StringComparison.Ordinal))
            {
                return word;
            }
        }

        return token;
    }

    /// <summary>
    /// Lower-case runs of letters and runs of digits: "FIT32" → fit, 32; "м'ясом" → мясом; "7+" → 7.
    /// Splitting letters from digits makes "Fit 32" and "FIT32" equal.
    /// </summary>
    public static List<string> Tokens(string text)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        var currentIsDigit = false;

        foreach (var c in text.ToLowerInvariant())
        {
            if (c is '\'' or '’' or '`' or 'ʼ')
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                var isDigit = char.IsDigit(c);
                if (current.Length > 0 && isDigit != currentIsDigit)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }

                current.Append(c);
                currentIsDigit = isDigit;
            }
            else if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    /// <summary>Letters and digits only, lower-case: "Pro Plan", "ProPlan" and "PRO-PLAN" are all "proplan".</summary>
    public static string Compact(string text) => string.Concat(Tokens(text));

    /// <summary>Start and length of the first run of tokens that spells <paramref name="compact"/>, or null.</summary>
    public static (int Start, int Length)? FindSpan(IReadOnlyList<string> tokens, string compact)
    {
        if (compact.Length == 0)
        {
            return null;
        }

        for (var start = 0; start < tokens.Count; start++)
        {
            var joined = new StringBuilder();
            for (var end = start; end < tokens.Count && joined.Length < compact.Length; end++)
            {
                joined.Append(tokens[end]);
                if (joined.Length == compact.Length && joined.ToString() == compact)
                {
                    return (start, end - start + 1);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Distinctive words of a name: canonical tokens without the brand (in any of its spellings, <see cref="BrandNames"/>),
    /// generic words and the brand's noise words.
    /// </summary>
    public static HashSet<string> Distinctive(string name, string? brandName)
    {
        var tokens = Tokens(name);
        var brandKey = brandName is null ? "" : Compact(brandName);
        foreach (var spelling in brandName is null ? [] : BrandNames.Spellings(brandName))
        {
            if (FindSpan(tokens, spelling) is { } span)
            {
                tokens.RemoveRange(span.Start, span.Length);
                break;
            }
        }

        BrandNoise.TryGetValue(brandKey, out var noise);
        return tokens
            .Where(t => !GenericWords.Contains(t) && !IsNoise(t, noise))
            .Select(Canonical)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static bool IsNoise(string token, (HashSet<string> Words, (int From, int To)? Numbers) noise) =>
        noise.Words is not null
        && (noise.Words.Contains(token)
            || (noise.Numbers is { } range && int.TryParse(token, out var n) && n >= range.From && n <= range.To));

    /// <summary>
    /// <see cref="Jaccard"/>, except that a flavor written on one side only is not held against the pair:
    /// "… Weight Control - качка та індичка" (MasterZoo) and "… Weight Control" (PetHouse) are compared without the flavor.
    /// <c>FlavorIgnored</c> tells the caller to accept such a match only if no other candidate scores the same,
    /// otherwise an offer without a flavor could land on any flavor of the line.
    /// </summary>
    public static (double Score, bool FlavorIgnored) Similarity(IReadOnlySet<string> a, IReadOnlySet<string> b)
    {
        var aFlavor = a.Any(Flavors.Contains);
        var bFlavor = b.Any(Flavors.Contains);
        if (aFlavor == bFlavor)
        {
            return (Jaccard(a, b), false);
        }

        return (Jaccard(a.Where(w => !Flavors.Contains(w)).ToHashSet(), b.Where(w => !Flavors.Contains(w)).ToHashSet()), true);
    }

    /// <summary>
    /// The candidate to accept: the best one at or above <paramref name="threshold"/>; none when the best score came from
    /// ignoring a flavor and another candidate has the same score (ambiguous).
    /// </summary>
    public static (T Item, double Score)? Best<T>(IEnumerable<(T Item, double Score, bool FlavorIgnored)> candidates, double threshold)
        where T : class
    {
        var ranked = candidates.Where(c => c.Score >= threshold).OrderByDescending(c => c.Score).ToList();
        if (ranked.Count == 0)
        {
            return null;
        }

        var best = ranked[0];
        if (best.FlavorIgnored && ranked.Count(c => c.Score == best.Score) > 1)
        {
            return null;
        }

        return (best.Item, best.Score);
    }

    /// <summary>|A ∩ B| / |A ∪ B|; two empty sets are not similar.</summary>
    public static double Jaccard(IReadOnlySet<string> a, IReadOnlySet<string> b)
    {
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var common = a.Count(b.Contains);
        return common / (double)(a.Count + b.Count - common);
    }
}
