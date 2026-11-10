using BuyKo.Data.Entities;

namespace BuyKo.Services.Products;

/// <summary>
/// Price per base unit, so different pack sizes can be compared:
/// weight → per kg, volume → per l, pieces → per piece (project overview, section 7.3).
/// </summary>
internal static class UnitPrice
{
    /// <summary>"kg", "l" or "pcs".</summary>
    public static string BaseUnit(PackUnit unit) => unit switch
    {
        PackUnit.Kg or PackUnit.G => "kg",
        PackUnit.L or PackUnit.Ml => "l",
        _ => "pcs",
    };

    /// <summary>Pack size expressed in base units: 400 g → 0.4 (kg).</summary>
    public static decimal InBaseUnits(decimal value, PackUnit unit) => unit is PackUnit.G or PackUnit.Ml ? value / 1000m : value;

    /// <summary>Price per base unit, rounded to kopecks: 598 ₴ for 2 kg → 299 ₴/kg.</summary>
    public static decimal PerBaseUnit(decimal price, decimal packValue, PackUnit unit)
    {
        var baseQuantity = InBaseUnits(packValue, unit);
        return baseQuantity > 0 ? Math.Round(price / baseQuantity, 2, MidpointRounding.AwayFromZero) : price;
    }
}
