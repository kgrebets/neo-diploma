using BuyKo.Data.Entities;
using static BuyKo.Data.Seeding.ReferenceData;

namespace BuyKo.Data.Seeding;

/// <summary>
/// Demo catalog for development and API tests until the worker writes real store data: <see cref="DemoSeeder"/> inserts it
/// into an empty database. Stores and URLs are fictional (*.example domains); prices are illustrative.
/// Edge cases are on purpose: out-of-stock offers (3, 23), a product nobody has in stock (4)
/// and products missing from some stores.
/// </summary>
internal static class SeedData
{
    private const int StoreA = 1;
    private const int StoreB = 2;
    private const int StoreC = 3;

    private static readonly DateTimeOffset SyncedAt = new(2026, 11, 9, 6, 0, 0, TimeSpan.Zero);

    private static readonly (int Id, string Code, string Name, string Url)[] StoreList =
    [
        (StoreA, "store-a", "Магазин A", "https://store-a.example"),
        (StoreB, "store-b", "Магазин B", "https://store-b.example"),
        (StoreC, "store-c", "Магазин C", "https://store-c.example"),
    ];

    /// <summary>Fresh entities on every call. Products of one brand get separate <see cref="BrandEntity"/> instances.</summary>
    public static DemoData Create() => new(CreateStores(), CreateProducts(), CreateUsers());

    /// <summary>
    /// Demo account: kostya@gmail.com / Qwerty123. The hash is PBKDF2-SHA256 in the format of
    /// BuyKo.Services.Auth.Pbkdf2PasswordHasher.
    /// </summary>
    private static List<UserEntity> CreateUsers() =>
    [
        new()
        {
            Email = "kostya@gmail.com",
            Name = "Костя",
            PasswordHash = "pbkdf2-sha256$100000$W7pdH0qLd0sk205W1Df83g==$IuXiHSxT1GjRCQdfdocyyFyKQ/1rpQDcxnJ/Q6BFVIw=",
            CreatedAt = SyncedAt,
        },
    ];

    private static List<StoreEntity> CreateStores() =>
        StoreList
            .Select(s => new StoreEntity { Id = s.Id, Code = s.Code, Name = s.Name, WebsiteUrl = s.Url, LastSyncAt = SyncedAt })
            .ToList();

    private static List<ProductEntity> CreateProducts() =>
    [
        // Корм для котів
        Product(1, "Royal Canin Indoor 27, сухий корм для котів, 2 кг", "Royal Canin", CatFood, 2m, PackUnit.Kg,
                InStock(StoreA, 689m), InStock(StoreB, 642m), InStock(StoreC, 598m, oldPrice: 649m))
            .Describe(IndoorLine, IndoorDescription, IndoorAttributes),
        Product(27, "Royal Canin Indoor 27, сухий корм для котів, 400 г", "Royal Canin", CatFood, 400m, PackUnit.G,
                InStock(StoreA, 199m), InStock(StoreB, 185m), InStock(StoreC, 192m))
            .Describe(IndoorLine, IndoorDescription, IndoorAttributes),
        Product(28, "Royal Canin Indoor 27, сухий корм для котів, 10 кг", "Royal Canin", CatFood, 10m, PackUnit.Kg,
                InStock(StoreA, 2890m), InStock(StoreB, 2745m), OutOfStock(StoreC, 2690m))
            .Describe(IndoorLine, IndoorDescription, IndoorAttributes),
        Product(2, "Purina Pro Plan Sterilised з лососем, 1,5 кг", "Purina Pro Plan", CatFood, 1.5m, PackUnit.Kg,
                InStock(StoreA, 545m), InStock(StoreB, 519m), InStock(StoreC, 562m))
            .Describe(null, "Повнораціонний корм для стерилізованих котів: допомагає підтримувати здорову вагу та роботу нирок.",
                ("Тип корму", "Сухий"), ("Вік тварини", "Дорослі, стерилізовані"), ("Основний смак", "Лосось")),
        Product(3, "Club 4 Paws Premium для дорослих котів, курка, 2 кг", "Club 4 Paws", CatFood, 2m, PackUnit.Kg,
                InStock(StoreA, 329m), OutOfStock(StoreB, 289m), InStock(StoreC, 309m))
            .Describe(null, null, ("Тип корму", "Сухий"), ("Вік тварини", "Дорослі"), ("Основний смак", "Курка")),
        Product(4, "Whiskas вологий корм з яловичиною в соусі, 85 г", "Whiskas", CatFood, 85m, PackUnit.G,
                OutOfStock(StoreA, 24m), OutOfStock(StoreB, 22m))
            .Describe(null, null, ("Тип корму", "Вологий"), ("Вік тварини", "Дорослі"), ("Основний смак", "Яловичина")),

        // Корм для собак
        Product(5, "Royal Canin Medium Adult, сухий корм для собак, 4 кг", "Royal Canin", DogFood, 4m, PackUnit.Kg,
                InStock(StoreA, 1489m), InStock(StoreB, 1435m), InStock(StoreC, 1520m))
            .Describe(MediumLine, MediumDescription, MediumAttributes),
        Product(29, "Royal Canin Medium Adult, сухий корм для собак, 15 кг", "Royal Canin", DogFood, 15m, PackUnit.Kg,
                InStock(StoreA, 4590m), InStock(StoreB, 4390m), InStock(StoreC, 4475m))
            .Describe(MediumLine, MediumDescription, MediumAttributes),
        Product(6, "Brit Premium by Nature Adult M з куркою, 3 кг", "Brit", DogFood, 3m, PackUnit.Kg,
                InStock(StoreA, 579m), InStock(StoreB, 612m))
            .Describe(null, null, ("Тип корму", "Сухий"), ("Розмір породи", "Середні"), ("Основний смак", "Курка")),
        Product(7, "Optimeal для собак середніх порід, індичка, 4 кг", "Optimeal", DogFood, 4m, PackUnit.Kg,
                InStock(StoreA, 699m), InStock(StoreB, 645m, oldPrice: 719m), InStock(StoreC, 672m))
            .Describe(null, null, ("Тип корму", "Сухий"), ("Розмір породи", "Середні"), ("Основний смак", "Індичка")),
        Product(8, "Pedigree вологий корм з яловичиною, 100 г", "Pedigree", DogFood, 100m, PackUnit.G,
                InStock(StoreA, 21m), InStock(StoreB, 23m), InStock(StoreC, 19m))
            .Describe(null, null, ("Тип корму", "Вологий"), ("Вік тварини", "Дорослі"), ("Основний смак", "Яловичина")),

        // Ласощі
        Product(9, "Dreamies подушечки з куркою для котів, 60 г", "Dreamies", Treats, 60m, PackUnit.G,
            InStock(StoreA, 59m), InStock(StoreB, 55m), InStock(StoreC, 62m)),
        Product(10, "Pedigree Dentastix для собак середніх порід, 7 шт", "Pedigree", Treats, 7m, PackUnit.Pcs,
            InStock(StoreA, 129m), InStock(StoreB, 119m, oldPrice: 139m), InStock(StoreC, 125m)),
        Product(11, "Josera Loopies з печінкою для собак, 150 г", "Josera", Treats, 150m, PackUnit.G,
            InStock(StoreA, 95m), InStock(StoreC, 89m)),

        // Наповнювачі для котів
        Product(12, "Catsan Hygiene Plus, мінеральний наповнювач, 10 л", "Catsan", CatLitter, 10m, PackUnit.L,
            InStock(StoreA, 369m), InStock(StoreB, 349m), InStock(StoreC, 389m)),
        Product(13, "Ever Clean Extra Strong Clumping, грудкувальний наповнювач, 10 л", "Ever Clean", CatLitter, 10m, PackUnit.L,
            InStock(StoreA, 699m), InStock(StoreB, 729m), InStock(StoreC, 685m)),
        Product(14, "Cat's Best Original, деревний наповнювач, 10 л", "Cat's Best", CatLitter, 10m, PackUnit.L,
            InStock(StoreA, 489m), InStock(StoreB, 455m)),

        // Іграшки
        Product(15, "Trixie м'ячик для собак з дзвіночком, 6 см", "Trixie", Toys, 1m, PackUnit.Pcs,
            InStock(StoreA, 89m), InStock(StoreB, 79m), InStock(StoreC, 85m)),
        Product(16, "Trixie вудка-дражнилка з пір'ям для котів, 50 см", "Trixie", Toys, 1m, PackUnit.Pcs,
            InStock(StoreA, 129m), InStock(StoreB, 139m), InStock(StoreC, 119m)),
        Product(17, "KONG Classic, іграшка для собак, розмір M", "KONG", Toys, 1m, PackUnit.Pcs,
            InStock(StoreA, 449m), InStock(StoreB, 469m), InStock(StoreC, 435m)),

        // Аксесуари
        Product(18, "Trixie нашийник нейлоновий, розмір M–L", "Trixie", Accessories, 1m, PackUnit.Pcs,
            InStock(StoreA, 189m), InStock(StoreB, 179m)),
        Product(19, "Flexi New Classic M, повідок-рулетка 5 м", "Flexi", Accessories, 1m, PackUnit.Pcs,
            InStock(StoreA, 899m), InStock(StoreB, 869m), InStock(StoreC, 915m)),
        Product(20, "Trixie миска керамічна, 300 мл", "Trixie", Accessories, 1m, PackUnit.Pcs,
            InStock(StoreA, 159m), InStock(StoreC, 149m)),

        // Догляд та гігієна
        Product(21, "Beaphar шампунь для котів, 200 мл", "Beaphar", CareHygiene, 200m, PackUnit.Ml,
            InStock(StoreA, 219m), InStock(StoreB, 205m), InStock(StoreC, 229m)),
        Product(22, "Croci пелюшки для собак 60×60 см, 10 шт", "Croci", CareHygiene, 10m, PackUnit.Pcs,
            InStock(StoreA, 249m), InStock(StoreB, 239m), InStock(StoreC, 259m)),
        Product(23, "Trixie щітка-пуходерка для котів і собак", "Trixie", CareHygiene, 1m, PackUnit.Pcs,
            InStock(StoreA, 179m), OutOfStock(StoreB, 169m), InStock(StoreC, 185m)),

        // Вітаміни та добавки
        Product(24, "Beaphar Kitty's Mix, вітаміни для котів, 180 табл.", "Beaphar", Vitamins, 180m, PackUnit.Pcs,
            InStock(StoreA, 389m), InStock(StoreB, 375m), InStock(StoreC, 399m)),
        Product(25, "GimCat Multi-Vitamin паста для котів, 50 г", "GimCat", Vitamins, 50m, PackUnit.G,
            InStock(StoreA, 189m), InStock(StoreB, 179m), InStock(StoreC, 195m)),
        Product(26, "8in1 Excel Calcium для собак, 155 табл.", "8in1", Vitamins, 155m, PackUnit.Pcs,
            InStock(StoreA, 349m), InStock(StoreB, 359m), InStock(StoreC, 335m)),
    ];

    private const string IndoorLine = "royal-canin-indoor-27";
    private const string IndoorDescription =
        "Повнораціонний сухий корм для дорослих котів, які живуть у приміщенні. Допомагає зменшити запах " +
        "котячого туалету й утворення грудок шерсті, підтримує здорову вагу при помірній активності.";
    private static readonly (string, string)[] IndoorAttributes =
        [("Тип корму", "Сухий"), ("Вік тварини", "Дорослі коти 1–7 років"), ("Особливості", "Для котів, що живуть у приміщенні")];

    private const string MediumLine = "royal-canin-medium-adult";
    private const string MediumDescription =
        "Повнораціонний сухий корм для дорослих собак середніх порід (11–25 кг). Підтримує природний захист організму " +
        "та здоров'я шкіри й шерсті.";
    private static readonly (string, string)[] MediumAttributes =
        [("Тип корму", "Сухий"), ("Розмір породи", "Середні, 11–25 кг"), ("Вік тварини", "Дорослі собаки 1–7 років")];

    /// <summary>Adds product-page details: variant line, description and characteristics.</summary>
    private static ProductEntity Describe(
        this ProductEntity product, string? lineKey, string? description, params (string Name, string Value)[] attributes)
    {
        product.LineKey = lineKey;
        product.Description = description;
        product.Attributes = attributes.Select(a => new ProductAttribute(a.Name, a.Value)).ToList();
        return product;
    }

    /// <summary>A product with its offers, already matched (the demo has no matching step).</summary>
    private static ProductEntity Product(
        int id, string name, string brand, int categoryId, decimal packSize, PackUnit unit, params OfferSeed[] offers) => new()
    {
        Id = id,
        Name = name,
        Brand = new BrandEntity { Name = brand, Slug = BrandEntity.SlugOf(brand) },
        CategoryId = categoryId,
        PackSizeValue = packSize,
        PackSizeUnit = unit,
        CreatedAt = SyncedAt,
        UpdatedAt = SyncedAt,
        Offers = offers
            .Select(o => new OfferEntity
            {
                StoreId = o.StoreId,
                ExternalId = id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                CategoryId = categoryId,
                MatchStatus = MatchStatus.Confirmed,
                Title = name,
                Brand = brand,
                Url = $"{StoreList.Single(s => s.Id == o.StoreId).Url}/products/{id}",
                PackSizeValue = packSize,
                PackSizeUnit = unit,
                Price = o.Price,
                OldPrice = o.OldPrice,
                InStock = o.IsInStock,
                FirstSeenAt = SyncedAt,
                LastSeenAt = SyncedAt,
            })
            .ToList(),
    };

    private static OfferSeed InStock(int storeId, decimal price, decimal? oldPrice = null) =>
        new(storeId, price, oldPrice, IsInStock: true);

    private static OfferSeed OutOfStock(int storeId, decimal price) =>
        new(storeId, price, OldPrice: null, IsInStock: false);

    private readonly record struct OfferSeed(int StoreId, decimal Price, decimal? OldPrice, bool IsInStock);
}

internal sealed record DemoData(IReadOnlyList<StoreEntity> Stores, IReadOnlyList<ProductEntity> Products, IReadOnlyList<UserEntity> Users);
