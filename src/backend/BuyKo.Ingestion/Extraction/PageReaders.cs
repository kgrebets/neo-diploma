using System.Text.Json.Nodes;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace BuyKo.Ingestion.Extraction;

/// <summary>
/// How the paths of a store config read a page: <see cref="JsonSelector"/> paths over the JSON the page embeds,
/// or <see cref="HtmlSelector"/> CSS selectors over its markup. <see cref="CatalogPageExtractor"/> works with either.
/// </summary>
/// <typeparam name="TNode">A product or a variant: a JSON object or an element.</typeparam>
internal interface IPageReader<TNode>
{
    /// <summary>What the path selects in the whole page (the products).</summary>
    IEnumerable<TNode> SelectAll(string path);

    /// <summary>What the path selects inside a node (the variants of a product).</summary>
    IEnumerable<TNode> Select(TNode node, string path);

    /// <summary>Text of a field of the node; null when the path is null or finds nothing.</summary>
    string? Text(TNode node, string? path);

    /// <summary>Texts the path finds in the whole page, first match first (pagination totals).</summary>
    IEnumerable<string> PageTexts(string path);
}

/// <summary>JSON roots of the page: flight data, a script with an id, schema.org blocks.</summary>
internal sealed class JsonPageReader(IReadOnlyList<JsonNode> roots) : IPageReader<JsonObject>
{
    public IEnumerable<JsonObject> SelectAll(string path) =>
        roots.SelectMany(root => JsonSelector.Select(root, path)).OfType<JsonObject>();

    public IEnumerable<JsonObject> Select(JsonObject node, string path) => JsonSelector.Select(node, path).OfType<JsonObject>();

    public string? Text(JsonObject node, string? path) => JsonSelector.Text(node, path);

    public IEnumerable<string> PageTexts(string path) =>
        roots.Select(root => JsonSelector.Text(root, path)).OfType<string>();
}

/// <summary>The markup of the page, for stores whose data is only in the product cards.</summary>
internal sealed class HtmlPageReader(IDocument document) : IPageReader<IElement>
{
    public static HtmlPageReader Parse(string html) => new(new HtmlParser().ParseDocument(html));

    public IEnumerable<IElement> SelectAll(string path) => HtmlSelector.Select(document, path);

    public IEnumerable<IElement> Select(IElement node, string path) => HtmlSelector.Select(node, path);

    public string? Text(IElement node, string? path) => HtmlSelector.Text(node, path);

    public IEnumerable<string> PageTexts(string path) =>
        document.DocumentElement is { } root && HtmlSelector.Text(root, path) is { } text ? [text] : [];
}
