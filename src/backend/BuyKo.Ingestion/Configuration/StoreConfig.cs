namespace BuyKo.Ingestion.Configuration;

/// <summary>
/// How to crawl one store: which catalog pages to visit, how to page through them and where the data sits.
/// Loaded from <c>stores/&lt;id&gt;.json</c> of the worker. Paths are <see cref="Extraction.JsonSelector"/> expressions,
/// or CSS selectors (<see cref="Extraction.HtmlSelector"/>) when the source is <see cref="ExtractionSources.Html"/>.
/// </summary>
public sealed record StoreConfig
{
    /// <summary>Stable store key, e.g. "pethouse". Used in <c>--store</c> and, later, in the database.</summary>
    public required string Id { get; init; }

    /// <summary>Store name shown to people, e.g. "PetHouse".</summary>
    public required string Name { get; init; }

    public required Uri Website { get; init; }

    /// <summary>
    /// False keeps the store out of a run over all stores (e.g. while it blocks the crawler);
    /// <c>--store &lt;id&gt;</c> still runs it, to check whether access is back.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Pause between two requests to this store, at least <see cref="IngestionLimits.MinRequestDelay"/>.</summary>
    public int RequestDelayMs { get; init; } = (int)IngestionLimits.MinRequestDelay.TotalMilliseconds;

    public required IReadOnlyList<CatalogConfig> Catalogs { get; init; }

    /// <summary>Without it only the first page of each catalog is read.</summary>
    public PaginationConfig? Pagination { get; init; }

    public required ExtractionConfig Extraction { get; init; }

    /// <summary>
    /// A method on purpose: a property named RequestDelay (even with [JsonIgnore]) would make System.Text.Json
    /// accept a "requestDelay" typo silently instead of rejecting it as an unknown key.
    /// </summary>
    public TimeSpan GetRequestDelay() => TimeSpan.FromMilliseconds(RequestDelayMs);
}

/// <summary>One catalog (category listing) of the store.</summary>
public sealed record CatalogConfig
{
    /// <summary>BuyKo category slug the products belong to, e.g. "cat-food".</summary>
    public required string Category { get; init; }

    /// <summary>Human-readable name for logs, e.g. "Сухий корм для котів".</summary>
    public required string Name { get; init; }

    /// <summary>First page of the catalog.</summary>
    public required Uri Url { get; init; }
}

public sealed record PaginationConfig
{
    /// <summary>URL of page 2, 3, …; placeholders <c>{catalogUrl}</c> and <c>{page}</c>.</summary>
    public required string PageUrl { get; init; }

    /// <summary>Optional path to the total number of products, to know the last page in advance.</summary>
    public string? TotalItems { get; init; }

    /// <summary>Optional path to the number of products per page (used together with <see cref="TotalItems"/>).</summary>
    public string? PageSize { get; init; }
}

public sealed record ExtractionConfig
{
    /// <summary>
    /// Where the data comes from: JSON (<see cref="ExtractionSources.NextFlight"/>, <see cref="ExtractionSources.JsonScript"/>,
    /// <see cref="ExtractionSources.JsonLd"/>) or the markup of product cards (<see cref="ExtractionSources.Html"/>).
    /// </summary>
    public required string Source { get; init; }

    /// <summary>Id of the script element with the JSON, for <see cref="ExtractionSources.JsonScript"/>, e.g. "serverApp-state".</summary>
    public string? ScriptId { get; init; }

    /// <summary>Path to the products of the page, e.g. <c>..catalog.goods[*]</c> or, for HTML, <c>.product-grid__item</c>.</summary>
    public required string Products { get; init; }

    public required ProductFieldsConfig Product { get; init; }

    /// <summary>Path from a product to its pack-size variants, e.g. <c>prices[*]</c>. Without it the product is the offer.</summary>
    public string? Variants { get; init; }

    public required VariantFieldsConfig Variant { get; init; }

    /// <summary>
    /// Base for relative product links, e.g. "https://masterzoo.ua/ua/" for links like "catalog/koti/…".
    /// Without it links are resolved against the catalog page URL.
    /// </summary>
    public Uri? LinkBase { get; init; }

    /// <summary>
    /// Remove the pack size label from the name when the store puts it there
    /// ("… Renal Plus 400 г - індичка" → "… Renal Plus - індичка"); the pack size has its own column.
    /// Only a label equal to the pack size is removed, so contradictions in store data stay visible.
    /// </summary>
    public bool StripPackSizeFromName { get; init; }

    /// <summary>When the pack size field is missing or not recognized, take the pack label from the name ("… Urinary 2 кг - курка").</summary>
    public bool PackSizeFromName { get; init; }

    /// <summary>
    /// Regular expressions applied to every name in order, before the pack size is looked for, for what one store adds
    /// to its names and the others do not: "Royal Canin (Роял Канін) Sterilised 7+ - Сухий корм для …" →
    /// "Royal Canin Sterilised 7+". Category words that every store writes are <see cref="Matching.ProductNaming"/>'s business.
    /// </summary>
    public IReadOnlyList<NameRewriteConfig>? NameRewrites { get; init; }
}

/// <summary>One step of <see cref="ExtractionConfig.NameRewrites"/>: .NET regex syntax, <c>$1</c> in the replacement.</summary>
public sealed record NameRewriteConfig
{
    public required string Pattern { get; init; }

    /// <summary>What a match becomes; without it the match is removed.</summary>
    public string Replacement { get; init; } = "";
}

/// <summary>Paths relative to a product.</summary>
public sealed record ProductFieldsConfig
{
    public string? Id { get; init; }

    /// <summary>Product name; may be omitted when only variants have names (<see cref="VariantFieldsConfig.Name"/>).</summary>
    public string? Name { get; init; }

    public string? Brand { get; init; }

    public string? Url { get; init; }

    /// <summary>
    /// Product photo; a relative link is resolved like <see cref="Url"/>; fallbacks separated by "||"
    /// ("img@data-src || img@src" for lazy loading). Leave it out for a store whose photos carry
    /// a watermark (PetHouse): the worker takes product photos only from stores that map this field.
    /// </summary>
    public string? Image { get; init; }
}

/// <summary>Paths relative to a variant (or to the product when there are no variants).</summary>
public sealed record VariantFieldsConfig
{
    public string? Id { get; init; }

    /// <summary>Name of this pack size, when the store names variants; wins over the product name.</summary>
    public string? Name { get; init; }

    /// <summary>Link to this pack size; wins over the product link.</summary>
    public string? Url { get; init; }

    /// <summary>Photo of this pack size; wins over the product photo.</summary>
    public string? Image { get; init; }

    /// <summary>Pack size text, e.g. "400 грамм".</summary>
    public string? PackSize { get; init; }

    public required string Price { get; init; }

    /// <summary>Price before discount; ignored when it is not higher than the price.</summary>
    public string? OldPrice { get; init; }

    /// <summary>
    /// The variant can be bought when the value is truthy ("1", "true", 1),
    /// or, if <see cref="InStockValues"/> is set, when the value is one of them (e.g. "in_stock").
    /// </summary>
    public string? InStock { get; init; }

    public IReadOnlyList<string>? InStockValues { get; init; }

    /// <summary>Truthy value means the variant cannot be bought. Without both flags the variant counts as in stock.</summary>
    public string? OutOfStock { get; init; }
}

public static class ExtractionSources
{
    /// <summary>Next.js App Router flight data: <c>self.__next_f.push([1, "…"])</c> scripts in the HTML.</summary>
    public const string NextFlight = "nextFlight";

    /// <summary>
    /// JSON in a script element with an id (<see cref="ExtractionConfig.ScriptId"/>): Angular SSR transfer state
    /// (<c>ng-state</c>, <c>serverApp-state</c>), Next.js Pages Router <c>__NEXT_DATA__</c>.
    /// </summary>
    public const string JsonScript = "jsonScript";

    /// <summary>
    /// schema.org markup: every <c>&lt;script type="application/ld+json"&gt;</c> block is a root
    /// (products are usually <c>[?@type=Product]</c> with <c>offers.price</c> and <c>offers.availability</c>).
    /// </summary>
    public const string JsonLd = "jsonLd";

    /// <summary>
    /// The markup itself, when a page embeds no JSON with prices: paths are CSS selectors
    /// (<c>.product-grid__item</c>, <c>a.title@href</c>, <c>@data-price-raw</c>; see <see cref="Extraction.HtmlSelector"/>).
    /// </summary>
    public const string Html = "html";

    public static readonly IReadOnlyList<string> All = [NextFlight, JsonScript, JsonLd, Html];
}

public static class IngestionLimits
{
    /// <summary>Never more than one request per second to a store, whatever the config says.</summary>
    public static readonly TimeSpan MinRequestDelay = TimeSpan.FromSeconds(1);

    /// <summary>Safety stop for a catalog whose pagination never ends (also when "the whole catalog" is asked for).</summary>
    public const int MaxPagesPerCatalog = 1000;
}
