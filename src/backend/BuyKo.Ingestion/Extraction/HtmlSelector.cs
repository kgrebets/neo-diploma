using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using AngleSharp.Css.Parser;
using AngleSharp.Dom;

namespace BuyKo.Ingestion.Extraction;

/// <summary>
/// CSS selectors for store configs with source <c>html</c>, when the data is only in the markup of product cards:
/// <list type="bullet">
/// <item><c>.product-grid__item</c> — elements (products, variants) inside the current element;</item>
/// <item>as a field: <c>a.title</c> — the text of the first match, <c>a.title@href</c> — its attribute;</item>
/// <item><c>@data-price-raw</c> — an attribute of the current element.</item>
/// </list>
/// Attribute values come with HTML entities decoded (<c>Royal&amp;#x20;Canin</c> → "Royal Canin").
/// </summary>
internal static partial class HtmlSelector
{
    private static readonly ConcurrentDictionary<string, Field> Cache = new(StringComparer.Ordinal);

    // What may follow '@': an attribute name. "a[href*='@']" has no attribute part.
    [GeneratedRegex(@"^[A-Za-z_:][-A-Za-z0-9_:.]*$")]
    private static partial Regex AttributeName();

    public static IEnumerable<IElement> Select(IParentNode node, string selector) => node.QuerySelectorAll(selector);

    /// <summary>The text or attribute the field names; null when the element or the attribute is missing.</summary>
    public static string? Text(IElement element, string? field)
    {
        if (field is null)
        {
            return null;
        }

        var (selector, attribute) = Cache.GetOrAdd(field, Parse);
        var target = selector is null ? element : element.QuerySelector(selector);
        return target is null ? null : attribute is null ? target.TextContent : target.GetAttribute(attribute);
    }

    /// <summary>A selector of elements: <c>.product-grid__variant-btn</c>.</summary>
    public static bool IsSelector(string selector) =>
        !string.IsNullOrWhiteSpace(selector) && new CssSelectorParser().ParseSelector(selector) is not null;

    /// <summary>A field: <c>selector</c>, <c>selector@attribute</c> or <c>@attribute</c>.</summary>
    public static bool IsField(string field)
    {
        try
        {
            return Parse(field).Selector is not { } selector || IsSelector(selector);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static Field Parse(string field)
    {
        var at = field.LastIndexOf('@');
        if (at >= 0 && AttributeName().IsMatch(field[(at + 1)..]))
        {
            var selector = field[..at].Trim();
            return new Field(selector.Length == 0 ? null : selector, field[(at + 1)..]);
        }

        return string.IsNullOrWhiteSpace(field)
            ? throw new FormatException("An empty field.")
            : new Field(field.Trim(), null);
    }

    private sealed record Field(string? Selector, string? Attribute);
}
