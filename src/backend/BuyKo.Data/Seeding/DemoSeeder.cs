using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.Seeding;

/// <summary>Fills an empty database with <see cref="SeedData"/>. A database that already has products is left alone.</summary>
internal static class DemoSeeder
{
    public static async Task SeedAsync(BuyKoDbContext db, CancellationToken ct = default)
    {
        if (await db.Products.AnyAsync(ct))
        {
            return;
        }

        var demo = SeedData.Create();
        ShareBrands(demo.Products);

        db.Stores.AddRange(demo.Stores);
        db.Products.AddRange(demo.Products);
        foreach (var user in demo.Users)
        {
            if (!await db.Users.AnyAsync(u => u.Email == user.Email, ct))
            {
                db.Users.Add(user);
            }
        }

        await db.SaveChangesAsync(ct);

        // Stores and products were inserted with their demo ids; move the identity sequences past them.
        await ResetIdentityAsync(db, "stores", ct);
        await ResetIdentityAsync(db, "products", ct);
    }

    /// <summary>
    /// Products of the same brand must point to one <see cref="BrandEntity"/>, otherwise the brand is inserted twice.
    /// Brands with the same slug are merged into the first instance.
    /// </summary>
    public static void ShareBrands(IEnumerable<ProductEntity> products)
    {
        var bySlug = new Dictionary<string, BrandEntity>(StringComparer.Ordinal);
        foreach (var product in products)
        {
            product.Brand = bySlug.TryAdd(product.Brand.Slug, product.Brand) ? product.Brand : bySlug[product.Brand.Slug];
        }
    }

    /// <summary>The next generated id of <paramref name="table"/> (a table name from code, never user input) becomes MAX(id) + 1.</summary>
    public static Task ResetIdentityAsync(BuyKoDbContext db, string table, CancellationToken ct)
    {
        var sql = $"SELECT setval(pg_get_serial_sequence('{table}', 'id'), GREATEST((SELECT MAX(id) FROM {table}), 1))";
        return db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
