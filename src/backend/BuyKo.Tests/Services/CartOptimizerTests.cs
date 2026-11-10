using BuyKo.Services.Optimization;

namespace BuyKo.Tests.Services;

/// <summary>
/// Control datasets with known answers (project overview, section 13.3) plus a randomized check
/// against a reference calculation.
/// </summary>
public sealed class CartOptimizerTests
{
    private const int A = 1, B = 2, C = 3;

    private static OptimizerItem Item(int productId, int quantity, params (int Store, decimal Price)[] prices) =>
        new(productId, quantity, prices.ToDictionary(p => p.Store, p => p.Price));

    [Fact]
    public void MinTotalPrice_BuysEachItemWhereItIsCheapest()
    {
        OptimizerItem[] cart =
        [
            Item(1, 1, (A, 689m), (B, 642m), (C, 598m)),
            Item(2, 2, (A, 62m), (B, 64m), (C, 55m)),
            Item(3, 1, (A, 245m), (B, 219m), (C, 236m)),
        ];

        var plan = CartOptimizer.MinTotalPrice(cart);

        Assert.Equal(598m + 2 * 55m + 219m, plan.Total);
        Assert.Equal(new Dictionary<int, int> { [1] = C, [2] = C, [3] = B }, plan.Assignment);
        Assert.Equal(2, plan.StoresCount);
    }

    [Fact]
    public void MinTotalPrice_OnEqualPrices_AvoidsAnExtraStore()
    {
        // Product 1 costs the same in A and B; product 2 is only in B, so buying everything in B is just as cheap.
        OptimizerItem[] cart = [Item(1, 1, (A, 100m), (B, 100m)), Item(2, 1, (B, 50m))];

        var plan = CartOptimizer.MinTotalPrice(cart);

        Assert.Equal(150m, plan.Total);
        Assert.Equal(1, plan.StoresCount);
        Assert.All(plan.Assignment.Values, store => Assert.Equal(B, store));
    }

    [Fact]
    public void MinStores_PrefersOneStore_AndTheCheapestOfThem()
    {
        OptimizerItem[] cart = [Item(1, 1, (A, 10m), (B, 12m)), Item(2, 1, (A, 20m), (B, 15m))];

        var cheapest = CartOptimizer.MinTotalPrice(cart);
        var fewest = CartOptimizer.MinStores(cart);

        Assert.Equal((25m, 2), (cheapest.Total, cheapest.StoresCount));
        Assert.Equal((27m, 1), (fewest.Total, fewest.StoresCount));
        Assert.All(fewest.Assignment.Values, store => Assert.Equal(B, store));
    }

    [Fact]
    public void MinStores_WhenNoStoreHasEverything_FindsTheSmallestCheapestCover()
    {
        // Two stores are needed; {A, B} (10 + 5) is cheaper than {C, B} (12 + 5).
        OptimizerItem[] cart = [Item(1, 1, (A, 10m), (C, 12m)), Item(2, 1, (B, 5m))];

        var plan = CartOptimizer.MinStores(cart);

        Assert.Equal(new Dictionary<int, int> { [1] = A, [2] = B }, plan.Assignment);
        Assert.Equal(15m, plan.Total);
        Assert.Null(CartOptimizer.BestSingleStore(cart));
    }

    [Fact]
    public void BestSingleStore_AndMaxTotal_AreTheBaselines()
    {
        OptimizerItem[] cart = [Item(1, 2, (A, 10m), (B, 12m)), Item(2, 1, (A, 20m), (B, 15m))];

        Assert.Equal((B, 39m), CartOptimizer.BestSingleStore(cart));
        Assert.Equal(2 * 12m + 20m, CartOptimizer.MaxTotal(cart));
    }

    [Fact]
    public void EmptyCart_CostsNothing()
    {
        Assert.Equal(0m, CartOptimizer.MinTotalPrice([]).Total);
        Assert.Equal(0, CartOptimizer.MinStores([]).StoresCount);
        Assert.Null(CartOptimizer.BestSingleStore([]));
    }

    [Fact]
    public void ManyStores_FallBackToGreedy_AndStillCoverEveryItem()
    {
        var stores = Enumerable.Range(1, CartOptimizer.MaxExactStores + 1).ToArray();
        OptimizerItem[] cart =
        [
            Item(1, 1, stores.Select(s => (s, 100m + s)).ToArray()),
            Item(2, 1, (stores[^1], 7m)),
        ];

        var cheapest = CartOptimizer.MinTotalPrice(cart);
        var fewest = CartOptimizer.MinStores(cart);

        Assert.Equal(101m + 7m, cheapest.Total);
        Assert.Equal(1, fewest.StoresCount);
        Assert.Equal(stores[^1], fewest.Assignment[1]);
    }

    /// <summary>
    /// 500 random carts over 3 stores (some products missing in some stores), compared with a reference:
    /// minimum total = sum of each item's cheapest price; the "fewest stores" plan never uses more stores
    /// and never costs less; every product is assigned to a store that sells it.
    /// </summary>
    [Fact]
    public void RandomCarts_MatchTheReferenceCalculation()
    {
        var random = new Random(20261110);

        for (var cartNo = 0; cartNo < 500; cartNo++)
        {
            var cart = Enumerable.Range(1, random.Next(1, 8))
                .Select(productId =>
                {
                    var prices = new[] { A, B, C }
                        .Where(_ => random.NextDouble() < 0.75)
                        .Select(store => (store, (decimal)random.Next(20, 1500)))
                        .ToArray();
                    return Item(productId, random.Next(1, 4), prices.Length > 0 ? prices : [(A, 100m)]);
                })
                .ToList();

            var cheapest = CartOptimizer.MinTotalPrice(cart);
            var fewest = CartOptimizer.MinStores(cart);

            Assert.Equal(cart.Sum(i => i.Prices.Values.Min() * i.Quantity), cheapest.Total);
            Assert.True(fewest.StoresCount <= cheapest.StoresCount);
            Assert.True(fewest.Total >= cheapest.Total);
            Assert.All(cart, item =>
            {
                Assert.Contains(cheapest.Assignment[item.ProductId], item.Prices.Keys);
                Assert.Contains(fewest.Assignment[item.ProductId], item.Prices.Keys);
            });
        }
    }
}
