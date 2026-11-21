using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BuyKo.Ingestion.Extraction;

/// <summary>
/// A small subset of JSONPath, enough for store configs:
/// <list type="bullet">
/// <item><c>title</c>, <c>.title</c> — property of the current object (names may contain '-');</item>
/// <item><c>..catalog</c> — property with this name at any depth;</item>
/// <item><c>[*]</c> — every item of an array, <c>[0]</c> — one item;</item>
/// <item><c>[?slug=packing]</c> — array items (or the object itself) whose property equals the text.</item>
/// </list>
/// Examples: <c>..catalog.goods[*]</c>, <c>variantAttributes[?attribute_slug=packing].value</c>.
/// A leading <c>$</c> is allowed and ignored.
/// </summary>
internal static class JsonSelector
{
    private static readonly ConcurrentDictionary<string, Step[]> Cache = new(StringComparer.Ordinal);

    public static IEnumerable<JsonNode> Select(JsonNode? root, string path)
    {
        if (root is null)
        {
            return [];
        }

        IEnumerable<JsonNode> current = [root];
        foreach (var step in Cache.GetOrAdd(path, Parse))
        {
            current = Apply(current, step);
        }

        return current;
    }

    public static JsonNode? SelectFirst(JsonNode? root, string? path) =>
        path is null ? null : Select(root, path).FirstOrDefault();

    /// <summary>Strings as is, numbers and booleans as their JSON text; objects and arrays have no text.</summary>
    public static string? Text(JsonNode? root, string? path) => SelectFirst(root, path) switch
    {
        JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        JsonValue value => value.ToJsonString(),
        _ => null,
    };

    public static bool TryParse(string path, [NotNullWhen(true)] out Step[]? steps)
    {
        try
        {
            steps = Parse(path);
            return true;
        }
        catch (FormatException)
        {
            steps = null;
            return false;
        }
    }

    private static Step[] Parse(string path)
    {
        var steps = new List<Step>();
        var i = path.StartsWith('$') ? 1 : 0;

        while (i < path.Length)
        {
            if (path.AsSpan(i).StartsWith(".."))
            {
                i += 2;
                steps.Add(new Step(StepKind.Descendant, ReadName(path, ref i)));
            }
            else if (path[i] == '.')
            {
                i++;
                steps.Add(new Step(StepKind.Child, ReadName(path, ref i)));
            }
            else if (path[i] == '[')
            {
                var end = path.IndexOf(']', i);
                if (end < 0)
                {
                    throw new FormatException($"Missing ']' in '{path}'.");
                }

                var inner = path[(i + 1)..end];
                steps.Add(ParseBracket(inner, path));
                i = end + 1;
            }
            else if (steps.Count == 0)
            {
                steps.Add(new Step(StepKind.Child, ReadName(path, ref i)));
            }
            else
            {
                throw new FormatException($"Unexpected '{path[i]}' in '{path}'.");
            }
        }

        return steps.Count > 0 ? [.. steps] : throw new FormatException("Empty path.");
    }

    private static Step ParseBracket(string inner, string path)
    {
        if (inner == "*")
        {
            return new Step(StepKind.AllItems);
        }

        if (int.TryParse(inner, out var index) && index >= 0)
        {
            return new Step(StepKind.Item, Index: index);
        }

        var equals = inner.IndexOf('=');
        if (inner.StartsWith('?') && equals > 1 && equals < inner.Length - 1)
        {
            return new Step(StepKind.Filter, Name: inner[1..equals], Value: inner[(equals + 1)..]);
        }

        throw new FormatException($"Unsupported '[{inner}]' in '{path}' (use [*], [0] or [?name=value]).");
    }

    private static string ReadName(string path, ref int i)
    {
        var start = i;
        while (i < path.Length && path[i] is not ('.' or '[' or ']'))
        {
            i++;
        }

        return i > start ? path[start..i] : throw new FormatException($"Missing property name at {start} in '{path}'.");
    }

    private static IEnumerable<JsonNode> Apply(IEnumerable<JsonNode> nodes, Step step) => step.Kind switch
    {
        StepKind.Child => nodes.OfType<JsonObject>().Select(o => o.TryGetPropertyValue(step.Name!, out var value) ? value : null).OfType<JsonNode>(),
        StepKind.Descendant => nodes.SelectMany(node => Descendants(node, step.Name!)),
        StepKind.AllItems => nodes.OfType<JsonArray>().SelectMany(array => array).OfType<JsonNode>(),
        StepKind.Filter => nodes
            .SelectMany(node => node is JsonArray array ? array.OfType<JsonNode>() : [node])
            .Where(node => node is JsonObject && Text(node, step.Name) == step.Value),
        _ => nodes.OfType<JsonArray>().Where(array => step.Index < array.Count).Select(array => array[step.Index]).OfType<JsonNode>(),
    };

    /// <summary>Values of every property named <paramref name="name"/> below <paramref name="node"/>, in document order.</summary>
    private static IEnumerable<JsonNode> Descendants(JsonNode node, string name)
    {
        var stack = new Stack<JsonNode>();
        stack.Push(node);

        while (stack.Count > 0)
        {
            var children = new List<JsonNode>();
            switch (stack.Pop())
            {
                case JsonObject obj:
                    foreach (var (key, value) in obj)
                    {
                        if (value is null)
                        {
                            continue;
                        }

                        if (key == name)
                        {
                            yield return value;
                        }

                        children.Add(value);
                    }

                    break;
                case JsonArray array:
                    children.AddRange(array.OfType<JsonNode>());
                    break;
            }

            // Reverse, so the stack pops children in document order.
            for (var i = children.Count - 1; i >= 0; i--)
            {
                stack.Push(children[i]);
            }
        }
    }

    internal enum StepKind
    {
        Child,
        Descendant,
        AllItems,
        Item,
        Filter,
    }

    internal sealed record Step(StepKind Kind, string? Name = null, int Index = 0, string? Value = null);
}
