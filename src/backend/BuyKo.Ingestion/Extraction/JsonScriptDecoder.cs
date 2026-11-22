using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace BuyKo.Ingestion.Extraction;

/// <summary>
/// Reads JSON that a page embeds in a script element with an id, e.g. Angular SSR transfer state
/// (<c>&lt;script id="serverApp-state" type="application/json"&gt;</c>, by default <c>ng-state</c>)
/// or Next.js Pages Router data (<c>__NEXT_DATA__</c>), and schema.org JSON-LD blocks.
/// The script text is plain JSON: browsers do not decode HTML entities inside scripts, and the server escapes "&lt;" as <c><</c>.
/// </summary>
internal static partial class JsonScriptDecoder
{
    private static readonly JsonDocumentOptions DocumentOptions = new() { MaxDepth = 1024 };

    [GeneratedRegex("""<script\b[^>]*?\bid\s*=\s*["']?(?<id>[^"'\s>]+)["']?[^>]*>(?<body>.*?)</script\s*>""",
        RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ScriptWithId();

    [GeneratedRegex("""<script\b[^>]*?\btype\s*=\s*["']?application/ld\+json["']?[^>]*>(?<body>.*?)</script\s*>""",
        RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex LinkedDataScript();

    /// <summary>
    /// Every schema.org block of the page (<c>&lt;script type="application/ld+json"&gt;</c>) as a root of its own:
    /// an object, an array of objects or an object with "@graph". Blocks that are not valid JSON are skipped.
    /// </summary>
    public static IReadOnlyList<JsonNode> DecodeLinkedData(string html)
    {
        var roots = new List<JsonNode>();
        foreach (Match match in LinkedDataScript().Matches(html))
        {
            try
            {
                if (JsonNode.Parse(match.Groups["body"].Value, documentOptions: DocumentOptions) is { } root)
                {
                    roots.Add(root);
                }
            }
            catch (JsonException)
            {
                // Hand-written markup is often broken; the products may be in another block.
            }
        }

        return roots;
    }

    /// <returns>The script's JSON as the only root, or nothing when the page has no such script or it is not JSON.</returns>
    public static IReadOnlyList<JsonNode> Decode(string html, string scriptId)
    {
        foreach (Match match in ScriptWithId().Matches(html))
        {
            if (!match.Groups["id"].ValueSpan.Equals(scriptId, StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                return JsonNode.Parse(match.Groups["body"].Value, documentOptions: DocumentOptions) is { } root ? [root] : [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        return [];
    }
}
