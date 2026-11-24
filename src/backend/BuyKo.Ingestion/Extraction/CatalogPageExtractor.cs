using System.Globalization;
using BuyKo.Ingestion.Configuration;
using BuyKo.Ingestion.Parsing;

namespace BuyKo.Ingestion.Extraction;

/// <summary>
/// Turns a catalog page into offers using the store's <see cref="ExtractionConfig"/>:
/// finds the data (the JSON the page embeds, or the product cards of the markup), selects products, then their pack-size variants.
/// </summary>
internal static class CatalogPageExtractor
{
    public static ExtractedPage Extract(string html, Uri pageUrl, StoreConfig store)
    {
        var x = store.Extraction;
        return x.Source switch
        {
            ExtractionSources.Html => Extract(HtmlPageReader.Parse(html), pageUrl, store),
            ExtractionSources.NextFlight => Extract(new JsonPageReader(NextFlightDecoder.Decode(html)), pageUrl, store),
            ExtractionSources.JsonScript when x.ScriptId is not null =>
                Extract(new JsonPageReader(JsonScriptDecoder.Decode(html, x.ScriptId)), pageUrl, store),
            ExtractionSources.JsonLd => Extract(new JsonPageReader(JsonScriptDecoder.DecodeLinkedData(html)), pageUrl, store),
            _ => throw new NotSupportedException($"Extraction source '{x.Source}' is not supported."),
        };
    }

    private static ExtractedPage Extract<TNode>(IPageReader<TNode> page, Uri pageUrl, StoreConfig store)
    {
        var x = store.Extraction;
        var offers = new List<ScrapedOffer>();
        var productIds = new List<string>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var productCount = 0;

        var linkBase = x.LinkBase ?? pageUrl;

        foreach (var product in page.SelectAll(x.Products))
        {
            var productId = Clean(page.Text(product, x.Product.Id));
            if (productId is not null && !seenIds.Add(productId))
            {
                continue;
            }

            var productName = NameOf(page.Text(product, x.Product.Name), x);
            var productOffer = new ScrapedOffer(
                StoreId: store.Id,
                StoreName: store.Name,
                ProductId: productId,
                VariantId: null,
                Name: productName ?? "",
                Brand: Clean(page.Text(product, x.Product.Brand)),
                Url: Absolute(linkBase, page.Text(product, x.Product.Url)),
                PackSizeText: null,
                PackSize: null,
                Price: null,
                OldPrice: null,
                InStock: false,
                ImageUrl: Image(linkBase, FirstText(page, product, x.Product.Image)));

            var productOffers = new List<ScrapedOffer>();
            var variants = x.Variants is null ? [product] : page.Select(product, x.Variants).ToList();

            if (variants.Count == 0 && productName is not null)
            {
                // Still listed, but no pack size can be bought (PetHouse: sold out or discontinued, "prices": []).
                productOffers.Add(productOffer);
            }

            foreach (var variant in variants)
            {
                var packText = Clean(page.Text(variant, x.Variant.PackSize));
                var name = NameOf(page.Text(variant, x.Variant.Name), x) ?? productName;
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

                var price = PriceParser.Parse(page.Text(variant, x.Variant.Price));
                var oldPrice = PriceParser.Parse(page.Text(variant, x.Variant.OldPrice));

                productOffers.Add(productOffer with
                {
                    VariantId = Clean(page.Text(variant, x.Variant.Id)),
                    Name = name,
                    Url = Absolute(linkBase, page.Text(variant, x.Variant.Url)) ?? productOffer.Url,
                    PackSizeText = packText,
                    PackSize = packSize,
                    Price = price,
                    OldPrice = oldPrice > price ? oldPrice : null,
                    InStock = IsInStock(page, variant, x.Variant),
                    ImageUrl = Image(linkBase, FirstText(page, variant, x.Variant.Image)) ?? productOffer.ImageUrl,
                });
            }

            // Nothing with a name: not a product (e.g. a banner in the same list).
            if (productOffers.Count == 0)
            {
                continue;
            }

            LeavePromoTwinsWithoutPackSize(productOffers);

            productCount++;
            if (productId is not null)
            {
                productIds.Add(productId);
            }

            offers.AddRange(productOffers);
        }

        return new ExtractedPage(offers, productIds, productCount, LastPage(page, store.Pagination));
    }

    /// <summary>
    /// A promo pack ("1.2 кг + 300 гр", "8+2 кг") that adds up to an amount the product is also sold in as a regular pack
    /// ("1.5 кг", "10 кг") is left without a pack size: a product takes one offer per store
    /// (<see cref="Matching.OfferMatcher"/>), and the regular pack is the one to compare. The promo offer is still stored
    /// and waits for matching, so it never turns into a second product with the same name and amount.
    /// </summary>
    private static void LeavePromoTwinsWithoutPackSize(List<ScrapedOffer> offers)
    {
        for (var i = 0; i < offers.Count; i++)
        {
            if (offers[i] is { PackSize: { } pack } promo && IsPromo(promo.PackSizeText)
                && offers.Any(o => o.PackSize is { } regular && !IsPromo(o.PackSizeText) && Matching.OfferMatcher.SameAmount(regular, pack)))
            {
                offers[i] = promo with { PackSize = null };
            }
        }

        static bool IsPromo(string? label) => label?.Contains('+', StringComparison.Ordinal) == true;
    }

    /// <summary>The name with the store's <see cref="ExtractionConfig.NameRewrites"/> applied, one space between words.</summary>
    private static string? NameOf(string? text, ExtractionConfig x)
    {
        var name = Clean(text);
        return name is not null && x.NameRewrites is { Count: > 0 } rewrites ? Clean(NameRewriter.Apply(name, rewrites)) : name;
    }

    private static bool IsInStock<TNode>(IPageReader<TNode> page, TNode variant, VariantFieldsConfig fields)
    {
        if (fields.InStock is not null)
        {
            var value = page.Text(variant, fields.InStock)?.Trim();
            return fields.InStockValues is { } values
                ? value is not null && values.Contains(value, StringComparer.OrdinalIgnoreCase)
                : IsTruthy(value);
        }

        return fields.OutOfStock is null || !IsTruthy(page.Text(variant, fields.OutOfStock)?.Trim());
    }

    /// <summary>"1", "true", "yes", any non-zero number.</summary>
    private static bool IsTruthy(string? value) =>
        value is not null
        && (value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) && number != 0));

    private static int? LastPage<TNode>(IPageReader<TNode> page, PaginationConfig? pagination)
    {
        if (pagination?.TotalItems is null || pagination.PageSize is null)
        {
            return null;
        }

        var total = FirstNumber(page, pagination.TotalItems);
        var pageSize = FirstNumber(page, pagination.PageSize);
        return total is > 0 && pageSize is > 0 ? (int)Math.Ceiling(total.Value / (double)pageSize.Value) : null;
    }

    private static int? FirstNumber<TNode>(IPageReader<TNode> page, string path) =>
        page.PageTexts(path)
            .Select(text => int.TryParse(text.Trim().Trim('"'), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : (int?)null)
            .FirstOrDefault(n => n is not null);

    /// <summary>
    /// The first of alternatives separated by <see cref="ImageAlternatives"/> that finds something:
    /// "img@data-src || img@src" — lazy-loaded cards keep the photo in data-src, the first cards of a page in src.
    /// </summary>
    private static string? FirstText<TNode>(IPageReader<TNode> page, TNode node, string? field) =>
        field?.Split(ImageAlternatives, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(path => page.Text(node, path))
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));

    public const string ImageAlternatives = "||";

    /// <summary>An http(s) photo link; placeholders like "data:image/gif…" (lazy loading) and other schemes are not photos.</summary>
    private static Uri? Image(Uri pageUrl, string? url) =>
        Absolute(pageUrl, url) is { Scheme: "http" or "https" } image ? image : null;

    private static Uri? Absolute(Uri pageUrl, string? url) =>
        string.IsNullOrWhiteSpace(url) ? null : Uri.TryCreate(pageUrl, url.Trim(), out var absolute) ? absolute : null;

    private static string? Clean(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : string.Join(' ', trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
