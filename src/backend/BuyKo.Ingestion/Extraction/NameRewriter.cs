using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using BuyKo.Ingestion.Configuration;

namespace BuyKo.Ingestion.Extraction;

/// <summary>Applies a store's <see cref="ExtractionConfig.NameRewrites"/> to a product name, in the order of the config.</summary>
internal static class NameRewriter
{
    /// <summary>Store names are short; a pattern that runs longer than this is a broken config, not a slow page.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);

    private static readonly ConcurrentDictionary<string, Regex> Cache = new(StringComparer.Ordinal);

    public static string Apply(string name, IEnumerable<NameRewriteConfig> rewrites) =>
        rewrites.Aggregate(name, (current, rewrite) => Compiled(rewrite.Pattern).Replace(current, rewrite.Replacement));

    /// <summary>Null when the pattern is a valid .NET regular expression, otherwise why it is not.</summary>
    public static string? Error(string pattern)
    {
        try
        {
            Compiled(pattern);
            return null;
        }
        catch (ArgumentException ex)
        {
            return ex.Message;
        }
    }

    private static Regex Compiled(string pattern) =>
        Cache.GetOrAdd(pattern, p => new Regex(p, RegexOptions.CultureInvariant, Timeout));
}
