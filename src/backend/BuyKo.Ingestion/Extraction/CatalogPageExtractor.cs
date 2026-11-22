using System.Globalization;
using System.Text.Json.Nodes;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Ingestion.Extraction;

/// <summary>
/// Turns a catalog page into offers using the store's <see cref="ExtractionConfig"/>:
/// finds the JSON the page embeds, selects products, then their pack-size variants.
/// </summary>
internal static class CatalogPageExtractor
{
    public static ExtractedPage Extract(string html, Uri pageUrl, StoreConfig store)
    {
        var x = store.Extraction;
        var roots = x.Source switch
        {
            ExtractionSources.NextFlight => NextFlightDecoder.Decode(html),
            ExtractionSources.JsonScript when x.ScriptId is not null => JsonScriptDecoder.Decode(html, x.ScriptId),
            ExtractionSources.JsonLd => JsonScriptDecoder.DecodeLinkedData(html),
            _ => throw new NotSupportedException($"Extraction source '{x.Source}' is not supported."),
        };

        var offers = new List<ScrapedOffer>();
        var productIds = new List<string>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var productCount = 0;

        var linkBase = x.LinkBase ?? pageUrl;

        foreach (var product in roots.SelectMany(root => JsonSelector.Select(root, x.Products)).OfType<JsonObject>())
        {
            var productId = JsonSelector.Text(product, x.Product.Id);
            if (productId is not null && !seenIds.Add(productId))
            {
                continue;
            }

            var productName = Clean(JsonSelector.Text(product, x.Product.Name));
            var productOffer = new ScrapedOffer(
                StoreId: store.Id,
                StoreName: store.Name,
                ProductId: productId,
                VariantId: null,
                Name: productName ?? "",
                Brand: Clean(JsonSelector.Text(product, x.Product.Brand)),
                Url: Absolute(linkBase, JsonSelector.Text(product, x.Product.Url)),
                PackSizeText: null,
                PackSize: null,
                Price: null,
                OldPrice: null,
                InStock: false);

            var productOffers = new List<ScrapedOffer>();
            var variants = x.Variants is null ? [product] : JsonSelector.Select(product, x.Variants).OfType<JsonObject>().ToList();

            if (variants.Count == 0 && productName is not null)
            {
                // Still listed, but no pack size can be bought (PetHouse: sold out or discontinued, "prices": []).
                productOffers.Add(productOffer);
            }

            foreach (var variant in variants)
            {
                var packText = Clean(JsonSelector.Text(variant, x.Variant.PackSize));
                var name = Clean(JsonSelector.Text(variant, x.Variant.Name)) ?? productName;
                if (name is null)
                {
                    continue;
                }

                PackSize? packSize = PackSizeParser.TryParse(packText, out var parsed) ? parsed : null;
                var inName = PackSizeParser.TryFind(name, out var namePack, out var labelIndex, out var labelLength);

                if (packSize is null && x.PackSizeFromName && inName)
                {
                    packSize = namePack;
                    packText ??= name.Substring(labelIndex, labelLength);
                }

                // Only a label that says the same as the pack size column goes; a contradiction stays visible.
                if (x.StripPackSizeFromName && inName && packSize == namePack)
                {
                    name = Clean(name.Remove(labelIndex, labelLength))?.Trim(' ', '-', ',') is { Length: > 0 } stripped ? stripped : name;
                }

                var price = PriceParser.Parse(JsonSelector.Text(variant, x.Variant.Price));
                var oldPrice = PriceParser.Parse(JsonSelector.Text(variant, x.Variant.OldPrice));

                productOffers.Add(productOffer with
                {
                    VariantId = JsonSelector.Text(variant, x.Variant.Id),
                    Name = name,
                    Url = Absolute(linkBase, JsonSelector.Text(variant, x.Variant.Url)) ?? productOffer.Url,
                    PackSizeText = packText,
                    PackSize = packSize,
                    Price = price,
                    OldPrice = oldPrice > price ? oldPrice : null,
                    InStock = IsInStock(variant, x.Variant),
                });
            }

            // Nothing with a name: not a product (e.g. a banner in the same list).
            if (productOffers.Count == 0)
            {
                continue;
            }

            productCount++;
            if (productId is not null)
            {
                productIds.Add(productId);
            }

            offers.AddRange(productOffers);
        }

        return new ExtractedPage(offers, productIds, productCount, LastPage(roots, store.Pagination));
    }

    private static bool IsInStock(JsonNode variant, VariantFieldsConfig fields)
    {
        if (fields.InStock is not null)
        {
            var value = JsonSelector.Text(variant, fields.InStock);
            return fields.InStockValues is { } values
                ? value is not null && values.Contains(value, StringComparer.OrdinalIgnoreCase)
                : IsTruthy(value);
        }

        return fields.OutOfStock is null || !IsTruthy(JsonSelector.Text(variant, fields.OutOfStock));
    }

    /// <summary>"1", "true", "yes", any non-zero number.</summary>
    private static bool IsTruthy(string? value) =>
        value is not null
        && (value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) && number != 0));

    private static int? LastPage(IReadOnlyList<JsonNode> roots, PaginationConfig? pagination)
    {
        if (pagination?.TotalItems is null || pagination.PageSize is null)
        {
            return null;
        }

        var total = FirstNumber(roots, pagination.TotalItems);
        var pageSize = FirstNumber(roots, pagination.PageSize);
        return total is > 0 && pageSize is > 0 ? (int)Math.Ceiling(total.Value / (double)pageSize.Value) : null;
    }

    private static int? FirstNumber(IReadOnlyList<JsonNode> roots, string path) =>
        roots
            .Select(root => JsonSelector.Text(root, path))
            .Select(text => int.TryParse(text?.Trim('"'), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : (int?)null)
            .FirstOrDefault(n => n is not null);

    private static Uri? Absolute(Uri pageUrl, string? url) =>
        string.IsNullOrWhiteSpace(url) ? null : Uri.TryCreate(pageUrl, url, out var absolute) ? absolute : null;

    private static string? Clean(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : string.Join(' ', trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
