using System.Text.RegularExpressions;

namespace BuyKo.Ingestion.Matching;

/// <summary>
/// The flavor part of a product name, in Ukrainian and said once: PetHouse writes "Savory Kitten Chicken With Fresh Turkey",
/// Zoolandia "… Turkey - індичка", MasterZoo "… - індичка та курка", РОСТ "Optimeal з індичкою". The flavor words leave
/// the line and come after it in the nominative case: "Savory Kitten, курка та індичка".
/// Names only: matching compares the stores' titles (<see cref="MatchText"/>), not product names.
/// </summary>
internal static partial class Flavors
{
    /// <summary>Flavor key (<see cref="MatchText.Canonical"/> or a word below) → how a name says it.</summary>
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["chicken"] = "курка", ["turkey"] = "індичка", ["salmon"] = "лосось", ["duck"] = "качка", ["lamb"] = "ягня",
        ["rabbit"] = "кролик", ["beef"] = "яловичина", ["tuna"] = "тунець", ["veal"] = "телятина", ["pork"] = "свинина",
        ["quail"] = "перепілка", ["venison"] = "оленина", ["trout"] = "форель", ["cod"] = "тріска", ["boar"] = "кабан",
        ["pheasant"] = "фазан", ["herring"] = "оселедець", ["fish"] = "риба", ["white"] = "біла риба", ["krill"] = "криль",
        ["pomegranate"] = "гранат", ["blueberry"] = "чорниця", ["pumpkin"] = "гарбуз", ["cranberry"] = "журавлина",
        ["oats"] = "овес",
        // Not flavors for matching, but part of the recipe the name tells: "Lamb & Rice", "Chicken & Rice with Anchovy".
        ["rice"] = "рис", ["anchovy"] = "анчоус", ["anchovies"] = "анчоус", ["poultry"] = "птиця", ["liver"] = "печінка",
        ["shrimp"] = "креветки", ["shrimps"] = "креветки", ["egg"] = "яйце", ["eggs"] = "яйце", ["pea"] = "горох",
        ["peas"] = "горох", ["apple"] = "яблуко", ["pear"] = "груша", ["sardine"] = "сардина", ["mackerel"] = "скумбрія",
        ["seafood"] = "морепродукти", ["vegetables"] = "овочі", ["spelt"] = "спельта", ["orange"] = "апельсин",
        ["fruit"] = "фрукти", ["fruits"] = "фрукти", ["sorghum"] = "сорго", ["melon"] = "диня", ["cantaloupe"] = "диня",
        ["coconut"] = "кокос", ["insect"] = "комахи", ["insects"] = "комахи", ["fennel"] = "фенхель", ["beet"] = "буряк",
        ["barley"] = "ячмінь", ["insekt"] = "комахи",
        // Store typos: "Chiken", and "Сhicken" with a Cyrillic "С".
        ["chiken"] = "курка", ["сhicken"] = "курка",
        // Mera writes the flavor twice, in English and German: "Salmon (Lachs)".
        ["lachs"] = "лосось", ["ente"] = "качка", ["huhn"] = "курка", ["forelle"] = "форель", ["rind"] = "яловичина",
        ["lamm"] = "ягня", ["truthahn"] = "індичка", ["geflugel"] = "птиця", ["geflügel"] = "птиця",
    };

    /// <summary>Ukrainian stems of the recipe words above (flavor stems are <see cref="MatchText.Canonical"/>'s).</summary>
    private static readonly (string Stem, string Key)[] Stems =
    [
        ("рис", "rice"), ("анчоус", "anchovy"), ("птиц", "poultry"), ("птах", "poultry"), ("печін", "liver"),
        ("кревет", "shrimp"), ("яйц", "egg"), ("горох", "pea"), ("овоч", "vegetables"), ("груш", "pear"), ("яблу", "apple"),
        ("спельт", "spelt"), ("апельсин", "orange"), ("куряч", "chicken"), ("комах", "insect"), ("фенхел", "fennel"),
    ];

    /// <summary>
    /// Words that join flavors and go with them: "Chicken With Fresh Turkey", "High in Veal", "Chicken meat",
    /// "з куркою та рисом", "Свіжа індичка". Alone they stay ("Hair &amp; Skin", "4 in 1", "High Protein").
    /// </summary>
    private static readonly HashSet<string> Connectors = new(StringComparer.Ordinal)
    {
        "with", "and", "in", "rich", "high", "fresh", "marine", "tropical", "meat", "entrees", "pulp",
        "&", "+", "/", ",", "з", "із", "зі", "та", "і", "й", "свіжа", "свіжий", "свіже", "свіжою", "свіжим", "свіжої",
        "мясо", "мясом", "філе",
    };

    /// <summary>A flavor right after a number is part of the line: "Orijen Six Fish".</summary>
    private static readonly HashSet<string> Numbers = new(StringComparer.Ordinal)
    {
        "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten",
    };

    [GeneratedRegex("([&/+,])")]
    private static partial Regex Separator();

    /// <summary>
    /// Removes the flavor phrases from <paramref name="text"/> ("Kitten Chicken With Fresh Turkey" → "Kitten") and adds their
    /// keys to <paramref name="keys"/> in the order they come, each once.
    /// </summary>
    public static string Take(string text, List<string> keys)
    {
        // Pieces of words: "Chicken&Rice" is "Chicken", "&", "Rice", so a flavor glued to another word is found too.
        var pieces = text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .SelectMany((word, w) => Separator().Split(word).Where(p => p.Length > 0).Select(p => (Word: w, Text: p)))
            .ToList();
        var kinds = pieces.Select(p => Kind(p.Text)).ToList();

        // A flavor after a number is part of the line: "Orijen Six Fish", "Six Fresh Fish".
        for (var i = 0; i < pieces.Count; i++)
        {
            var before = i - 1;
            while (before >= 0 && kinds[before] == PieceKind.Connector)
            {
                before--;
            }

            if (kinds[i] == PieceKind.Flavor && before >= 0 && IsNumber(pieces[before].Text))
            {
                kinds[i] = PieceKind.Other;
            }
        }

        var removed = new bool[pieces.Count];
        for (var start = 0; start < pieces.Count; start++)
        {
            if (kinds[start] == PieceKind.Other)
            {
                continue;
            }

            var end = start;
            while (end + 1 < pieces.Count && kinds[end + 1] != PieceKind.Other)
            {
                end++;
            }

            // A run of flavors and connectors with at least one flavor is a flavor phrase; connectors alone stay ("Hair & Skin").
            if (Enumerable.Range(start, end - start + 1).Any(i => kinds[i] == PieceKind.Flavor))
            {
                for (var i = start; i <= end; i++)
                {
                    removed[i] = true;
                    if (kinds[i] == PieceKind.Flavor && Key(pieces[i].Text) is { } key && !keys.Contains(key))
                    {
                        keys.Add(key);
                    }
                }
            }

            start = end;
        }

        // A connector glued to a word that stays belongs to that word: "7+ Chicken" keeps "7+".
        for (var i = 0; i < pieces.Count; i++)
        {
            if (removed[i] && kinds[i] == PieceKind.Connector
                && pieces.Select((p, j) => (p.Word, j)).Any(x => x.Word == pieces[i].Word && kinds[x.j] == PieceKind.Other))
            {
                removed[i] = false;
            }
        }

        // A word keeps its own separators ("7+", "Hair & Skin"); one that lost a flavor loses the separator left hanging.
        var words = pieces
            .Select((p, i) => (p.Word, p.Text, Removed: removed[i]))
            .GroupBy(p => p.Word)
            .Select(g => g.Any(p => p.Removed)
                ? string.Concat(g.Where(p => !p.Removed).Select(p => p.Text)).Trim('&', '/', '+', ',')
                : string.Concat(g.Select(p => p.Text)))
            .Where(w => w.Length > 0);
        return string.Join(' ', words);
    }

    /// <summary>
    /// The flavor part of the name: the store's own flavor text (after " - ") in the nominative case
    /// ("з яловичиною" → "яловичина", "кролик/журавлина" → "кролик та журавлина"), with the flavors of the line it does not
    /// name before it. Null when there is none.
    /// </summary>
    public static string? Describe(IReadOnlyList<string> lineKeys, string? storeFlavor)
    {
        var suffix = string.IsNullOrWhiteSpace(storeFlavor) ? null : Nominative(storeFlavor.Trim());
        var named = suffix is null ? [] : MatchText.Tokens(suffix).Select(Key).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var missing = Said(lineKeys.Where(k => !named.Contains(k)).ToList());

        if (suffix is null)
        {
            return missing.Count == 0 ? null : List(missing);
        }

        if (missing.Count == 0)
        {
            return suffix;
        }

        // "курка" + "індичка та качка" → "курка, індичка та качка"; "курка" + "рис" → "курка та рис".
        return suffix.Contains(" та ", StringComparison.Ordinal) || suffix.Contains(',', StringComparison.Ordinal)
            ? $"{string.Join(", ", missing)}, {suffix}"
            : List([.. missing, suffix]);
    }

    /// <summary>"з яловичиною" → "яловичина", "курка/індичка" → "курка та індичка"; text with other words keeps them.</summary>
    private static string Nominative(string flavor)
    {
        var words = MatchText.Tokens(flavor);
        var content = words.Where(w => !Connectors.Contains(w)).ToList();
        if (content.Count > 0 && content.All(w => Key(w) is not null))
        {
            return List(Said(content.Select(w => Key(w)!).Distinct().ToList()));
        }

        return Regex.Replace(flavor, @"\s*/\s*", " та ");
    }

    /// <summary>Names of the keys; "fish" goes when "white" (біла риба) is there.</summary>
    private static List<string> Said(List<string> keys) =>
        keys.Where(k => k != "fish" || !keys.Contains("white")).Select(k => Names[k]).Distinct().ToList();

    /// <summary>"курка", "курка та рис", "курка, рис та анчоус".</summary>
    private static string List(IReadOnlyList<string> items) =>
        items.Count == 1 ? items[0] : $"{string.Join(", ", items.Take(items.Count - 1))} та {items[^1]}";

    private static string? Key(string word)
    {
        var token = MatchText.Tokens(word) is [var single] ? single : null;
        if (token is null)
        {
            return null;
        }

        var canonical = MatchText.Canonical(token);
        if (Names.ContainsKey(canonical))
        {
            return canonical;
        }

        foreach (var (stem, key) in Stems)
        {
            if (token.StartsWith(stem, StringComparison.Ordinal))
            {
                return key;
            }
        }

        return null;
    }

    private static PieceKind Kind(string piece) =>
        Connectors.Contains(piece.ToLowerInvariant()) || Connectors.Contains(MatchText.Compact(piece)) ? PieceKind.Connector
        : Key(piece) is null ? PieceKind.Other
        : PieceKind.Flavor;

    /// <summary>A number word ("Six"); digits are ages and protein shares ("7+ Chicken" is a chicken food).</summary>
    private static bool IsNumber(string piece) => Numbers.Contains(piece.ToLowerInvariant());

    private enum PieceKind
    {
        Other,
        Flavor,
        Connector,
    }
}
