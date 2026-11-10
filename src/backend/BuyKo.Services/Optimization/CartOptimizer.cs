namespace BuyKo.Services.Optimization;

/// <summary>A cart line that can be bought: quantity and the in-stock price per store.</summary>
/// <param name="Prices">Store id → in-stock price per pack. Never empty.</param>
internal sealed record OptimizerItem(int ProductId, int Quantity, IReadOnlyDictionary<int, decimal> Prices);

/// <summary>Where to buy each product and what it costs in total.</summary>
/// <param name="Assignment">Product id → store id.</param>
internal sealed record OptimizerPlan(decimal Total, IReadOnlyDictionary<int, int> Assignment)
{
    public int StoresCount => Assignment.Values.Distinct().Count();
}

/// <summary>
/// Cart optimization (project overview, section 7). Pure functions over prices, independent of storage and HTTP.
///
/// Both strategies look at subsets of stores: a subset is feasible when every item is sold in it,
/// and its cost is the sum of each item's cheapest price inside the subset times its quantity.
/// <list type="bullet">
/// <item><b>Minimum total price</b>: the cheapest feasible subset; among equally cheap ones, the one with fewer stores.
/// Equals buying each item where it is cheapest, but avoids an extra store when prices tie.</item>
/// <item><b>Minimum number of stores</b>: the smallest feasible subset (a set cover problem); among those, the cheapest.</item>
/// </list>
/// Exhaustive search over 2^n subsets is exact and instant for the MVP's 3 stores (7 subsets).
/// Above <see cref="MaxExactStores"/> stores it falls back to per-item minimum and greedy set cover.
/// </summary>
internal static class CartOptimizer
{
    public const int MaxExactStores = 16;

    private static readonly OptimizerPlan Empty = new(0m, new Dictionary<int, int>());

    public static OptimizerPlan MinTotalPrice(IReadOnlyList<OptimizerItem> items)
    {
        if (items.Count == 0)
        {
            return Empty;
        }

        var stores = StoresOf(items);
        if (stores.Count > MaxExactStores)
        {
            return Assign(items, stores);
        }

        return FeasibleSubsets(items, stores)
            .Select(subset => Assign(items, subset))
            .OrderBy(plan => plan.Total)
            .ThenBy(plan => plan.StoresCount)
            .First();
    }

    public static OptimizerPlan MinStores(IReadOnlyList<OptimizerItem> items)
    {
        if (items.Count == 0)
        {
            return Empty;
        }

        var stores = StoresOf(items);
        if (stores.Count > MaxExactStores)
        {
            return Assign(items, GreedyCover(items));
        }

        return FeasibleSubsets(items, stores)
            .Select(subset => Assign(items, subset))
            .OrderBy(plan => plan.StoresCount)
            .ThenBy(plan => plan.Total)
            .First();
    }

    /// <summary>Cheapest way to buy everything in one store, or null when no store sells every item.</summary>
    public static (int StoreId, decimal Total)? BestSingleStore(IReadOnlyList<OptimizerItem> items)
    {
        if (items.Count == 0)
        {
            return null;
        }

        return StoresOf(items)
            .Where(store => items.All(item => item.Prices.ContainsKey(store)))
            .Select(store => ((int StoreId, decimal Total)?)(store, items.Sum(item => item.Prices[store] * item.Quantity)))
            .OrderBy(option => option!.Value.Total)
            .ThenBy(option => option!.Value.StoreId)
            .FirstOrDefault();
    }

    /// <summary>Sum of the highest in-stock price of each item: the "worst case" baseline for savings.</summary>
    public static decimal MaxTotal(IReadOnlyList<OptimizerItem> items) =>
        items.Sum(item => item.Prices.Values.Max() * item.Quantity);

    /// <summary>Each item goes to its cheapest store within <paramref name="stores"/> (ties: lower store id).</summary>
    private static OptimizerPlan Assign(IReadOnlyList<OptimizerItem> items, IReadOnlyCollection<int> stores)
    {
        var assignment = new Dictionary<int, int>();
        var total = 0m;

        foreach (var item in items)
        {
            var best = item.Prices
                .Where(offer => stores.Contains(offer.Key))
                .OrderBy(offer => offer.Value)
                .ThenBy(offer => offer.Key)
                .First();

            assignment[item.ProductId] = best.Key;
            total += best.Value * item.Quantity;
        }

        return new OptimizerPlan(total, assignment);
    }

    /// <summary>Every subset of stores in which all items can be bought, smaller subsets first.</summary>
    private static IEnumerable<IReadOnlyCollection<int>> FeasibleSubsets(IReadOnlyList<OptimizerItem> items, IReadOnlyList<int> stores)
    {
        var subsets = new List<IReadOnlyCollection<int>>();
        for (var mask = 1; mask < 1 << stores.Count; mask++)
        {
            var subset = new HashSet<int>();
            for (var bit = 0; bit < stores.Count; bit++)
            {
                if ((mask & (1 << bit)) != 0)
                {
                    subset.Add(stores[bit]);
                }
            }

            if (items.All(item => item.Prices.Keys.Any(subset.Contains)))
            {
                subsets.Add(subset);
            }
        }

        // Deterministic order for ties: smaller subsets, then lower store ids.
        return subsets
            .OrderBy(subset => subset.Count)
            .ThenBy(subset => string.Join(',', subset.Order()), StringComparer.Ordinal);
    }

    /// <summary>Greedy set cover: repeatedly take the store that sells the most still-uncovered items.</summary>
    private static IReadOnlyCollection<int> GreedyCover(IReadOnlyList<OptimizerItem> items)
    {
        var uncovered = items.ToList();
        var chosen = new HashSet<int>();

        while (uncovered.Count > 0)
        {
            var store = uncovered
                .SelectMany(item => item.Prices.Keys)
                .GroupBy(id => id)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .First()
                .Key;

            chosen.Add(store);
            uncovered.RemoveAll(item => item.Prices.ContainsKey(store));
        }

        return chosen;
    }

    private static List<int> StoresOf(IReadOnlyList<OptimizerItem> items) =>
        items.SelectMany(item => item.Prices.Keys).Distinct().Order().ToList();
}
