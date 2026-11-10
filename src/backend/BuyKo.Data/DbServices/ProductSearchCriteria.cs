namespace BuyKo.Data.DbServices;

/// <summary>Filters and paging for a product search.</summary>
/// <param name="Text">Trimmed search text matched against name and brand, or null for no text filter.</param>
/// <param name="CategorySlug">Category slug, or null for all categories.</param>
/// <param name="Skip">Number of matches to skip (paging).</param>
/// <param name="Take">Maximum number of matches to return (paging).</param>
public sealed record ProductSearchCriteria(string? Text, string? CategorySlug, int Skip, int Take);
