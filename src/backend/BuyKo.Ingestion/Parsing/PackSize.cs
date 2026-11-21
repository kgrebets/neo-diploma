using System.Globalization;
using System.Text.RegularExpressions;
using BuyKo.Data.Entities;

namespace BuyKo.Ingestion.Parsing;

/// <summary>Pack size of an offer, e.g. 400 g or 1.5 kg.</summary>
public readonly record struct PackSize(decimal Value, PackUnit Unit)
{
    private static readonly CultureInfo Ukrainian = CultureInfo.GetCultureInfo("uk-UA");

    /// <summary>"400 г", "1,5 кг".</summary>
    public override string ToString() => $"{Value.ToString("0.###", Ukrainian)} {UnitLabel(Unit)}";

    public static string UnitLabel(PackUnit unit) => unit switch
    {
        PackUnit.Kg => "кг",
        PackUnit.G => "г",
        PackUnit.L => "л",
        PackUnit.Ml => "мл",
        _ => "шт",
    };
}

/// <summary>
/// Turns store labels like "400 грамм", "1,5 кг", "200 + 200 грамів" or "1,5 кг + 400 г" into a <see cref="PackSize"/>.
/// Promo packs ("… + …") are added up; a part without a unit takes the unit of the next part ("8+2 кг").
/// </summary>
internal static partial class PackSizeParser
{
    private static readonly Dictionary<string, PackUnit> Units = new(StringComparer.OrdinalIgnoreCase)
    {
        ["г"] = PackUnit.G, ["гр"] = PackUnit.G, ["грам"] = PackUnit.G, ["грами"] = PackUnit.G, ["грамів"] = PackUnit.G,
        ["грамм"] = PackUnit.G, ["граммов"] = PackUnit.G, ["g"] = PackUnit.G, ["gr"] = PackUnit.G,
        ["кг"] = PackUnit.Kg, ["kg"] = PackUnit.Kg,
        ["мл"] = PackUnit.Ml, ["ml"] = PackUnit.Ml,
        ["л"] = PackUnit.L, ["l"] = PackUnit.L, ["літр"] = PackUnit.L, ["літри"] = PackUnit.L, ["літрів"] = PackUnit.L,
        ["литр"] = PackUnit.L, ["литра"] = PackUnit.L, ["литров"] = PackUnit.L,
        ["шт"] = PackUnit.Pcs, ["pcs"] = PackUnit.Pcs,
    };

    // One part of a label: "400 грамм", "1,5 кг", or a bare number before "+": "8".
    [GeneratedRegex(@"^\s*(?<amount>\d+(?:[.,]\d+)?)\s*(?<unit>\p{L}+)?\.?\s*$")]
    private static partial Regex Part();

    // Something that may be a pack label inside a longer text: "4кг", "1,2 кг + 300 г"; checked with TryParse.
    // The first part must have its own unit, so age marks are not taken for weight: "Sterilised 7+ 1,5 кг" → "1,5 кг",
    // and nothing may stand right before it, so "2+1 шт" does not yield "1 шт".
    [GeneratedRegex(@"(?<![\p{L}\d.,+])\d+(?:[.,]\d+)?\s*\p{L}+\.?(?:\s*\+\s*\d+(?:[.,]\d+)?\s*(?:\p{L}+\.?)?)*")]
    private static partial Regex Candidate();

    /// <summary>
    /// Finds the last pack label inside a text such as a product name:
    /// "Royal Canin Kitten Maine Coon 4кг" → 4 kg, "Sterilised 7+, 1,2 кг + 300 г" → 1.5 kg.
    /// </summary>
    /// <param name="index">Where the label starts in <paramref name="text"/>.</param>
    /// <param name="length">Label length, without trailing spaces.</param>
    public static bool TryFind(string? text, out PackSize packSize, out int index, out int length)
    {
        (packSize, index, length) = (default, 0, 0);
        if (text is null)
        {
            return false;
        }

        var found = false;
        foreach (Match candidate in Candidate().Matches(text))
        {
            if (TryParse(candidate.Value, out var parsed))
            {
                (packSize, index, length, found) = (parsed, candidate.Index, candidate.Value.TrimEnd().Length, true);
            }
        }

        return found;
    }

    public static bool TryParse(string? text, out PackSize packSize)
    {
        packSize = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = new List<(decimal Amount, PackUnit? Unit)>();
        foreach (var part in text.Split('+'))
        {
            var match = Part().Match(part);
            if (!match.Success)
            {
                return false;
            }

            PackUnit? unit = null;
            if (match.Groups["unit"].Success)
            {
                if (!Units.TryGetValue(match.Groups["unit"].Value, out var known))
                {
                    return false;
                }

                unit = known;
            }

            parts.Add((decimal.Parse(match.Groups["amount"].Value.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture), unit));
        }

        // "8+2 кг": a part without a unit takes the unit of the next part, so the last part needs one ("400 г + 8" does not).
        if (parts[^1].Unit is not { } next)
        {
            return false;
        }

        for (var i = parts.Count - 1; i >= 0; i--)
        {
            next = parts[i].Unit ?? next;
            parts[i] = (parts[i].Amount, next);
        }

        var units = parts.Select(p => p.Unit!.Value).Distinct().ToList();
        var (total, totalUnit) = units switch
        {
            [var single] => (parts.Sum(p => p.Amount), single),
            _ when units.All(u => u is PackUnit.Kg or PackUnit.G) => (parts.Sum(p => p.Unit == PackUnit.G ? p.Amount / 1000 : p.Amount), PackUnit.Kg),
            _ when units.All(u => u is PackUnit.L or PackUnit.Ml) => (parts.Sum(p => p.Unit == PackUnit.Ml ? p.Amount / 1000 : p.Amount), PackUnit.L),
            _ => (0m, PackUnit.Pcs),
        };

        if (total <= 0)
        {
            return false;
        }

        packSize = new PackSize(total, totalUnit);
        return true;
    }
}
