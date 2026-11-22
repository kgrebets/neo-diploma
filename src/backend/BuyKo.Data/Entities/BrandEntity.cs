using System.Text;

namespace BuyKo.Data.Entities;

/// <summary>Product brand, e.g. "Royal Canin". Table <c>brands</c>.</summary>
public sealed class BrandEntity
{
    public int Id { get; set; }

    /// <summary>Name as shown to shoppers.</summary>
    public required string Name { get; set; }

    /// <summary>Normalized key used to match store data to brands: "ROYAL CANIN" and "Royal canin" are both "royal-canin".</summary>
    public required string Slug { get; set; }

    /// <summary>"Royal Canin" → "royal-canin", "Cat's Best" → "cats-best": lower-case letters and digits joined by '-'.</summary>
    public static string SlugOf(string name)
    {
        var slug = new StringBuilder(name.Length);
        foreach (var c in name.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
            {
                slug.Append(c);
            }
            else if (c is not ('\'' or '’' or '`') && slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        return slug.ToString().TrimEnd('-');
    }
}
