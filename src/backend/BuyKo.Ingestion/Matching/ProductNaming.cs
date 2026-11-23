using System.Globalization;
using System.Text.RegularExpressions;
using BuyKo.Data.Entities;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Ingestion.Matching;

/// <summary>
/// The name a product shows in the catalog: <b>brand + line [+ for whom, when the line does not say it] [, flavor], pack size</b>,
/// e.g. "Royal Canin Kitten Sterilised, 400 г", "Club 4 Paws Premium, кролик, 2 кг",
/// "Pro Plan Індичка для стерилізованих котів, 1,5 кг".
/// The category ("Сухий корм для котів", "корм сухий д/котів") is the catalog's business, not the product's name:
/// MasterZoo and РОСТ put it into every title, PetHouse never does.
/// </summary>
internal static partial class ProductNaming
{
    private static readonly CultureInfo Ukrainian = CultureInfo.GetCultureInfo("uk-UA");

    /// <summary>Audience that adds nothing in a cat-food catalog: "для котів", "для дорослих котів".</summary>
    private static readonly HashSet<string> PlainAudience = new(StringComparer.Ordinal) { "котів", "кішок", "кота" };

    // "сухий корм", "корм сухий", a lone "корм"; "корму" (in "набір … корму") is left alone.
    [GeneratedRegex(@"\b(сухий|сухой)\s+корм\b|\bкорм\s+(сухий|сухой)\b|\bкорм\b", RegexOptions.IgnoreCase)]
    private static partial Regex CategoryWords();

    // "д/котів", "д/стериліз.котів", "д/СТЕРИЛ." → "для …"
    [GeneratedRegex(@"\bд/\s*", RegexOptions.IgnoreCase)]
    private static partial Regex ShortFor();

    // РОСТ adds its own article number: "… курка/гранат 156406".
    [GeneratedRegex(@"\s\d{6,}\b")]
    private static partial Regex ArticleNumber();

    // One audience: "для котів", "для кошенят", "для стерилізованих котів", "для дорослих котів", "для стериліз.котів".
    [GeneratedRegex(@"\bдля\s+(?<who>(дорослих\s+)?[^\s,]+(\s+(котів|кішок))?)", RegexOptions.IgnoreCase)]
    private static partial Regex Audience();

    /// <summary>"<see cref="Clean"/>, <paramref name="pack"/>".</summary>
    public static string DisplayName(string title, string brandName, PackSize pack) => $"{Clean(title, brandName)}, {pack}";

    /// <summary>The title without category words, article numbers and shouting, with the brand first and the flavor last.</summary>
    public static string Clean(string title, string brandName)
    {
        // MasterZoo: "… Renal Plus - індичка".
        var dash = title.IndexOf(" - ", StringComparison.Ordinal);
        var flavor = dash >= 0 ? title[(dash + 3)..].Trim() : null;
        var text = dash >= 0 ? title[..dash] : title;

        text = ArticleNumber().Replace(text, "");
        text = ShortFor().Replace(text, "для ");
        text = CategoryWords().Replace(text, " ");

        // What comes before the brand is the store's category prefix ("для кошенят перської породи", "Набір … корму для котів").
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        var prefix = "";
        if (FindBrand(words, MatchText.Compact(brandName)) is { } brand)
        {
            prefix = string.Join(' ', words.Take(brand.Start));
            words.RemoveRange(0, brand.Start + brand.Length);
        }

        var rest = string.Join(' ', words);
        var line = Audience().Replace(rest, " ");

        // An audience after the brand stays where the store put it (normalized), unless the line already says it.
        rest = Audience().Replace(rest, m => AudiencePhrase(m.Groups["who"].Value, line) is { } phrase ? $" {phrase} " : " ");

        var name = $"{brandName} {Tidy(rest)}".Trim();

        // The prefix: a set keeps its "Набір …"; an audience nobody else mentions goes after the line.
        var prefixLine = Audience().Replace(prefix, " ");
        if (prefixLine.Contains("набір", StringComparison.OrdinalIgnoreCase))
        {
            name = $"{Tidy(prefixLine)} {name}";
        }

        foreach (Match m in Audience().Matches(prefix))
        {
            if (AudiencePhrase(m.Groups["who"].Value, line) is { } phrase && !name.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                name = $"{name} {phrase}";
            }
        }

        return string.IsNullOrWhiteSpace(flavor) || SaysAlready(name, flavor) ? name : $"{name}, {Tidy(flavor)}";
    }

    /// <summary>
    /// The name already says the flavor: "Pro Plan Renal Plus Sterilised Adult Turkey" and "індичка",
    /// "Savory Gourmand Turkey and Duck" and "індичка/качка".
    /// </summary>
    private static bool SaysAlready(string name, string flavor)
    {
        var flavorWords = MatchText.Distinctive(flavor, brandName: null);
        var nameWords = MatchText.Tokens(name).Select(MatchText.Canonical).ToHashSet(StringComparer.Ordinal);
        return flavorWords.Count > 0 && flavorWords.IsSubsetOf(nameWords);
    }

    /// <summary>
    /// The title to name a product after: one without category words if a store has it (PetHouse writes plain
    /// "Royal Canin Indoor 27"), otherwise the oldest offer's.
    /// </summary>
    public static string? ChooseTitle(IEnumerable<OfferEntity> offers) =>
        offers
            .OrderBy(o => CategoryWords().IsMatch(o.Title) ? 1 : 0)
            .ThenBy(o => o.Id == 0 ? int.MaxValue : o.Id)
            .Select(o => o.Title)
            .FirstOrDefault();

    /// <summary>
    /// Null when the audience is plain ("для котів") or the line already says it ("Kitten"); otherwise the phrase,
    /// with the usual ones normalized ("д/стериліз.котів" → "для стерилізованих котів").
    /// </summary>
    private static string? AudiencePhrase(string who, string line)
    {
        var key = who.Split([' ', ',', '.', '/'], StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.ToLowerInvariant())
            .FirstOrDefault(w => w != "дорослих");
        if (key is null || PlainAudience.Contains(key))
        {
            return null;
        }

        var canonical = MatchText.Canonical(key);
        var lineWords = MatchText.Tokens(line).Select(MatchText.Canonical).ToHashSet(StringComparer.Ordinal);
        if (lineWords.Contains(canonical))
        {
            return null;
        }

        return canonical switch
        {
            "sterilised" => "для стерилізованих котів",
            "kitten" => "для кошенят",
            _ => $"для {who.Trim()}",
        };
    }

    /// <summary>Words whose letters and digits spell the brand: "Клуб4Лапи" for "Клуб 4 Лапи", "Opti Meal" for "Optimeal".</summary>
    private static (int Start, int Length)? FindBrand(List<string> words, string brandKey)
    {
        for (var start = 0; start < words.Count; start++)
        {
            var joined = "";
            for (var end = start; end < words.Count && joined.Length < brandKey.Length; end++)
            {
                joined += MatchText.Compact(words[end]);
                if (joined == brandKey)
                {
                    return (start, end - start + 1);
                }
            }
        }

        return null;
    }

    /// <summary>One space between words, no stray punctuation at the ends, "INDOOR" → "Indoor" (short abbreviations like "GF", "ШКТ" stay).</summary>
    private static string Tidy(string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Calm);
        return string.Join(' ', words).Trim(' ', ',', '.', '-', '/', ';');
    }

    private static string Calm(string word)
    {
        if (word.Count(char.IsLetter) < 4 || word.Any(char.IsLower))
        {
            return word;
        }

        var lower = word.ToLower(Ukrainian);
        var first = lower.IndexOf(lower.First(char.IsLetter));
        return string.Concat(lower[..first], char.ToUpper(lower[first], Ukrainian), lower[(first + 1)..]);
    }
}
