using System.Text.Json;
using BuyKo.Ingestion.Extraction;

namespace BuyKo.Ingestion.Configuration;

/// <summary>Reads and validates store configs. A broken config fails loudly before any request is sent.</summary>
public static class StoreConfigLoader
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // A typo in a key would otherwise be ignored silently.
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>All <c>*.json</c> files of the directory, ordered by file name.</summary>
    public static IReadOnlyList<StoreConfig> LoadDirectory(string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Store config directory not found: {directory}");
        }

        return Directory.EnumerateFiles(directory, "*.json")
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(file => Parse(File.ReadAllText(file), Path.GetFileName(file)))
            .ToList();
    }

    /// <param name="source">File name for error messages.</param>
    public static StoreConfig Parse(string json, string source)
    {
        StoreConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<StoreConfig>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{source}: {ex.Message}", ex);
        }

        if (config is null)
        {
            throw new InvalidDataException($"{source}: the file is empty.");
        }

        var errors = Validate(config);
        if (errors.Count > 0)
        {
            throw new InvalidDataException($"{source}: {string.Join(" ", errors)}");
        }

        return config;
    }

    internal static List<string> Validate(StoreConfig config)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(config.Id) || !config.Id.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-'))
        {
            errors.Add("'id' must contain only lowercase latin letters, digits and '-'.");
        }

        if (config.GetRequestDelay() < IngestionLimits.MinRequestDelay)
        {
            errors.Add($"'requestDelayMs' must be at least {IngestionLimits.MinRequestDelay.TotalMilliseconds} ms.");
        }

        if (config.Catalogs.Count == 0)
        {
            errors.Add("'catalogs' must list at least one catalog.");
        }

        if (config.Pagination is { } pagination)
        {
            if (!pagination.PageUrl.Contains("{page}", StringComparison.Ordinal))
            {
                errors.Add("'pagination.pageUrl' must contain {page}.");
            }

            if ((pagination.TotalItems is null) != (pagination.PageSize is null))
            {
                errors.Add("'pagination.totalItems' and 'pagination.pageSize' go together.");
            }
        }

        switch (config.Extraction.Source)
        {
            case ExtractionSources.JsonScript when string.IsNullOrWhiteSpace(config.Extraction.ScriptId):
                errors.Add($"'extraction.source' '{ExtractionSources.JsonScript}' needs 'extraction.scriptId', e.g. 'ng-state'.");
                break;
            case ExtractionSources.NextFlight or ExtractionSources.JsonLd when config.Extraction.ScriptId is not null:
                errors.Add($"'extraction.scriptId' is used only with '{ExtractionSources.JsonScript}'.");
                break;
            case var source when ExtractionSources.All.Contains(source):
                break;
            default:
                errors.Add($"'extraction.source' '{config.Extraction.Source}' is not supported " +
                    $"(use {string.Join(", ", ExtractionSources.All.Select(s => $"'{s}'"))}).");
                break;
        }

        if (config.Extraction.Product.Name is null && config.Extraction.Variant.Name is null)
        {
            errors.Add("'extraction.product.name' or 'extraction.variant.name' must be set.");
        }

        if (config.Extraction.Variant.InStockValues is not null && config.Extraction.Variant.InStock is null)
        {
            errors.Add("'extraction.variant.inStockValues' needs 'extraction.variant.inStock'.");
        }

        foreach (var (name, path) in Paths(config))
        {
            if (path is not null && !JsonSelector.TryParse(path, out _))
            {
                errors.Add($"'{name}' is not a valid path: '{path}'.");
            }
        }

        return errors;
    }

    private static IEnumerable<(string Name, string? Path)> Paths(StoreConfig config)
    {
        var x = config.Extraction;
        yield return ("pagination.totalItems", config.Pagination?.TotalItems);
        yield return ("pagination.pageSize", config.Pagination?.PageSize);
        yield return ("extraction.products", x.Products);
        yield return ("extraction.variants", x.Variants);
        yield return ("extraction.product.id", x.Product.Id);
        yield return ("extraction.product.name", x.Product.Name);
        yield return ("extraction.product.brand", x.Product.Brand);
        yield return ("extraction.product.url", x.Product.Url);
        yield return ("extraction.variant.id", x.Variant.Id);
        yield return ("extraction.variant.name", x.Variant.Name);
        yield return ("extraction.variant.url", x.Variant.Url);
        yield return ("extraction.variant.packSize", x.Variant.PackSize);
        yield return ("extraction.variant.price", x.Variant.Price);
        yield return ("extraction.variant.oldPrice", x.Variant.OldPrice);
        yield return ("extraction.variant.inStock", x.Variant.InStock);
        yield return ("extraction.variant.outOfStock", x.Variant.OutOfStock);
    }
}
