using System.Globalization;

namespace BuyKo.Ingestion.Parsing;

/// <summary>Reads prices as stores write them: "199,75", "2 050,00 ₴", "4037.50", "1 234 грн".</summary>
internal static class PriceParser
{
    /// <returns>The price in hryvnias, or null when there is no positive number in the text.</returns>
    public static decimal? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        // Keep digits and separators: drops spaces (incl. non-breaking), "₴", "грн".
        var digits = new string(text.Where(c => char.IsAsciiDigit(c) || c is ',' or '.').ToArray()).Trim(',', '.');
        if (digits.Length == 0)
        {
            return null;
        }

        // The last separator followed by 1–2 digits is the decimal one; any other separator groups thousands.
        var last = digits.LastIndexOfAny([',', '.']);
        var hasFraction = last >= 0 && digits.Length - last - 1 is 1 or 2;
        var whole = (hasFraction ? digits[..last] : digits).Replace(",", "").Replace(".", "");
        var normalized = hasFraction ? $"{whole}.{digits[(last + 1)..]}" : whole;

        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price) && price > 0
            ? price
            : null;
    }
}
