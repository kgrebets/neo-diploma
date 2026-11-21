using System.Globalization;
using BuyKo.Ingestion.Extraction;

namespace BuyKo.Ingestion.Output;

/// <summary>One offer as a console line: «назва — магазин — фасування — ціна».</summary>
public static class OfferLine
{
    private static readonly CultureInfo Ukrainian = CultureInfo.GetCultureInfo("uk-UA");

    public const string OutOfStock = "немає в наявності";

    /// <example>Royal Canin Indoor 27 — PetHouse — 400 г — 199,75 ₴</example>
    public static string Format(ScrapedOffer offer)
    {
        var pack = offer.PackSize?.ToString() ?? offer.PackSizeText ?? "фасування невідоме";
        var price = !offer.InStock ? OutOfStock
            : offer.Price is { } value ? Money(value)
            : "ціну не знайдено";

        return $"{offer.Name} — {offer.StoreName} — {pack} — {price}";
    }

    /// <summary>"2 050 ₴", "199,75 ₴".</summary>
    public static string Money(decimal value) =>
        $"{value.ToString(value == decimal.Truncate(value) ? "#,0" : "#,0.00", Ukrainian)} ₴";
}
