using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BuyKo.Data.Database;

/// <summary>Stores an enum as its lower-case name ("kg", "pending"), readable in SQL and stable when members are reordered.</summary>
internal sealed class LowercaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => value.ToString().ToLowerInvariant(),
    text => Enum.Parse<TEnum>(text, true))
    where TEnum : struct, Enum
{
    /// <summary>"'kg', 'g', 'l', 'ml', 'pcs'": the allowed values for a check constraint.</summary>
    public static string SqlValues() =>
        string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name.ToLowerInvariant()}'"));
}
