using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace BuyKo.Ingestion.Extraction;

/// <summary>
/// Reads the data a Next.js (App Router) page embeds for hydration: scripts <c>self.__next_f.push([1, "…"])</c>.
/// Joined together, the strings form rows <c>&lt;id&gt;:&lt;payload&gt;</c>; JSON rows end with a newline, text rows
/// (<c>&lt;id&gt;:T&lt;hex byte length&gt;,&lt;text&gt;</c>) have no terminator, so they are skipped by length.
/// The JSON rows hold the server props — for a catalog page, the products with prices and stock.
/// </summary>
internal static partial class NextFlightDecoder
{
    // React element trees nest deeply; the default limit of 64 is not enough.
    private static readonly JsonDocumentOptions DocumentOptions = new() { MaxDepth = 1024 };

    [GeneratedRegex("""self\.__next_f\.push\(\[1,("(?:[^"\\]|\\.)*")\]\)""")]
    private static partial Regex PushedChunk();

    public static IReadOnlyList<JsonNode> Decode(string html)
    {
        var flight = new StringBuilder();
        foreach (Match match in PushedChunk().Matches(html))
        {
            // The argument is a JS string literal produced by JSON.stringify, so it is valid JSON.
            flight.Append(JsonSerializer.Deserialize<string>(match.Groups[1].ValueSpan));
        }

        return ParseRows(Encoding.UTF8.GetBytes(flight.ToString()));
    }

    private static List<JsonNode> ParseRows(ReadOnlySpan<byte> data)
    {
        var rows = new List<JsonNode>();
        var pos = 0;

        while (pos < data.Length)
        {
            var colon = data[pos..].IndexOf((byte)':');
            if (colon < 0)
            {
                break;
            }

            pos += colon + 1;

            if (pos < data.Length && data[pos] == (byte)'T')
            {
                var comma = data[pos..].IndexOf((byte)',');
                if (comma < 0 || !int.TryParse(data.Slice(pos + 1, comma - 1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var length))
                {
                    break;
                }

                pos = Math.Min(data.Length, pos + comma + 1 + length);
                continue;
            }

            var newline = data[pos..].IndexOf((byte)'\n');
            var line = newline < 0 ? data[pos..] : data.Slice(pos, newline);
            pos = newline < 0 ? data.Length : pos + newline + 1;

            // Other rows are module references (I[…]), hints (HL[…]) and plain strings: not data.
            if (line.Length > 0 && line[0] is (byte)'[' or (byte)'{')
            {
                try
                {
                    if (JsonNode.Parse(line, documentOptions: DocumentOptions) is { } row)
                    {
                        rows.Add(row);
                    }
                }
                catch (JsonException)
                {
                    // A row we cannot read is not fatal: the products may be in another one.
                }
            }
        }

        return rows;
    }
}
