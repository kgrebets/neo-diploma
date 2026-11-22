using System.Text;

namespace BuyKo.Ingestion.Matching;

/// <summary>Text normalization for matching: tokens of a product name without generic words.</summary>
internal static class MatchText
{
    /// <summary>
    /// Words every dry-food title has ("Сухий корм для котів", "корм сухий д/котів") and connectors.
    /// What tells products apart stays: line, age ("кошенят"), flavor, numbers.
    /// </summary>
    private static readonly HashSet<string> GenericWords = new(StringComparer.Ordinal)
    {
        "сухий", "сухого", "сухой", "корм", "корми", "корму", "для", "д", "котів", "кішок", "кішки", "кота", "котам",
        "кошек", "котов", "дорослих", "взрослых", "повнораціонний", "з", "із", "зі", "та", "і", "й", "в", "у",
        "cat", "cats", "dry", "food", "for", "with", "and",
    };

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

    /// <summary>Distinctive words of a name: tokens without the brand and generic words.</summary>
    public static HashSet<string> Distinctive(string name, string? brandName)
    {
        var tokens = Tokens(name);
        if (brandName is not null && FindSpan(tokens, Compact(brandName)) is { } span)
        {
            tokens.RemoveRange(span.Start, span.Length);
        }

        return tokens.Where(t => !GenericWords.Contains(t)).ToHashSet(StringComparer.Ordinal);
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
