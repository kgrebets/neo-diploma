using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Services.Products;

namespace BuyKo.Services.Optimization;

internal sealed class OptimizationService(IProductDbService productDb) : IOptimizationService
{
    public async Task<CartOptimizationDto> OptimizeAsync(IReadOnlyList<CartLine> lines, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lines.Count, IOptimizationService.MaxLines);
        if (lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
        {
            throw new ArgumentException("Cart lines must have distinct product ids.", nameof(lines));
        }

        var products = (await productDb.GetByIdsAsync(lines.Select(l => l.ProductId).ToList(), ct))
            .ToDictionary(p => p.Id);

        var available = new List<(CartLine Line, ProductEntity Product)>();
        var unavailable = new List<UnavailableCartItemDto>();

        foreach (var line in lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                unavailable.Add(new UnavailableCartItemDto(line.ProductId, null, null, line.Quantity, "notFound"));
            }
            else if (!product.Offers.Any(o => o.InStock))
            {
                unavailable.Add(new UnavailableCartItemDto(line.ProductId, product.Name, ImageOf(product), line.Quantity, "noOffers"));
            }
            else
            {
                available.Add((line, product));
            }
        }

        var optimizerItems = available
            .Select(x => new OptimizerItem(
                x.Product.Id,
                x.Line.Quantity,
                x.Product.Offers.Where(o => o.InStock).ToDictionary(o => o.StoreId, o => o.Price)))
            .ToList();

        var plans = new[]
        {
            ToPlan(IOptimizationService.MinTotalPrice, CartOptimizer.MinTotalPrice(optimizerItems), available),
            ToPlan(IOptimizationService.MinStores, CartOptimizer.MinStores(optimizerItems), available),
        };

        var items = available
            .Select(x => new CartItemDto(
                x.Product.Id,
                x.Product.Name,
                x.Product.Category.Name,
                ImageOf(x.Product),
                new PackSizeDto(x.Product.PackSizeValue, x.Product.PackSizeUnit.ToString().ToLowerInvariant()),
                x.Line.Quantity,
                x.Product.Offers
                    .OrderBy(o => o.StoreId)
                    .Select(o => new CartOfferDto(o.StoreId, o.Store.Name, o.Price, o.InStock, o.Url))
                    .ToList()))
            .ToList();

        return new CartOptimizationDto(
            "UAH",
            items,
            plans,
            CartOptimizer.MaxTotal(optimizerItems),
            CartOptimizer.BestSingleStore(optimizerItems)?.Total,
            unavailable);
    }

    private static CartPlanDto ToPlan(string strategy, OptimizerPlan plan, IReadOnlyList<(CartLine Line, ProductEntity Product)> available)
    {
        var groups = available
            .GroupBy(x => plan.Assignment[x.Product.Id])
            .Select(group =>
            {
                var lines = group
                    .Select(x =>
                    {
                        var offer = x.Product.Offers.First(o => o.StoreId == group.Key && o.InStock);
                        return (Offer: offer, Line: new CartPlanLineDto(
                            x.Product.Id, x.Line.Quantity, offer.Price, offer.Price * x.Line.Quantity, offer.Url));
                    })
                    .ToList();

                var store = lines[0].Offer.Store;
                return new CartStoreGroupDto(
                    store.Id,
                    store.Name,
                    store.WebsiteUrl,
                    lines.Sum(l => l.Line.LineTotal),
                    lines.Sum(l => l.Line.Quantity),
                    lines.Select(l => l.Line).ToList());
            })
            .OrderByDescending(g => g.Subtotal)
            .ThenBy(g => g.StoreId)
            .ToList();

        return new CartPlanDto(strategy, plan.Total, groups.Count, groups);
    }

    // Products have no photos of their own yet, so the category image stands in.
    private static string ImageOf(ProductEntity product) => product.ImageUrl ?? product.Category.ImageUrl;
}
