using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using BuyKo.Data.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace BuyKo.Tests.Database;

/// <summary>
/// PostgreSQL for the database and API tests: two databases next to the main one, on the same server and with the same
/// connection string (user secrets, <c>ConnectionStrings:BuyKo</c>, or <c>ConnectionStrings:BuyKoTests</c> when set),
/// created on first use and migrated on every run:
/// <list type="bullet">
/// <item><c>&lt;main&gt;_tests</c> — emptied and filled by every test (<see cref="Seed"/>);</item>
/// <item><c>&lt;main&gt;_api_tests</c> — the demo catalog, reset once per run, for the real API (<see cref="Api"/>).</item>
/// </list>
/// The main database is never written to: every database this fixture touches must end with "_tests".
/// Tests of the <see cref="DatabaseCollection"/> run one after another.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private const string TestsConnectionStringName = "BuyKoTests";

    private readonly List<IDisposable> _disposables = [];
    private string _testsConnectionString = "";
    private string _apiConnectionString = "";
    private ApiFactory? _api;

    /// <summary>The real API on its own database with the demo catalog.</summary>
    public ApiFactory Api => _api ??= Track(new ApiFactory(_apiConnectionString));

    public async Task InitializeAsync()
    {
        // ConnectionStrings:BuyKoTests — a server where the tests may create their databases (Neon), when the main
        // database lives on a hosting that allows only one database; otherwise the main connection string's server.
        var configuration = DatabaseSetup.LocalConfiguration();
        var main = (configuration.GetConnectionString(TestsConnectionStringName) is { Length: > 0 } tests ? tests : null)
            ?? DatabaseSetup.FindConnectionString(configuration)
            ?? throw new InvalidOperationException(
                "Database tests need the PostgreSQL connection string. " + DatabaseSetup.MissingConnectionStringHelp +
                " The tests create and use separate databases '<name>_tests' and '<name>_api_tests', never the main one.");

        var server = new NpgsqlConnectionStringBuilder(DatabaseSetup.Normalize(main));
        _testsConnectionString = await PrepareAsync(server, $"{server.Database}_tests");
        _apiConnectionString = await PrepareAsync(server, $"{server.Database}_api_tests");

        await using var api = CreateContext(_apiConnectionString);
        Truncate(api);
        api.Categories.AddRange(ReferenceData.Categories());
        await api.SaveChangesAsync();
        await DemoSeeder.SeedAsync(api);
        ResetIdentities(api);
    }

    public Task DisposeAsync()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Empties the tests database and writes <see cref="TestData.Categories"/>, <see cref="TestData.Stores"/> and
    /// <paramref name="products"/>. Returns a fresh context for the code under test.
    /// </summary>
    internal BuyKoDbContext Seed(params ProductEntity[] products)
    {
        using (var db = CreateContext(_testsConnectionString))
        {
            Truncate(db);
            db.Categories.AddRange(TestData.Categories());
            db.Stores.AddRange(TestData.Stores());
            DemoSeeder.ShareBrands(products);
            db.Products.AddRange(products);
            db.SaveChanges();
            ResetIdentities(db);
        }

        return NewContext();
    }

    /// <summary>Empties the tests database and writes what a fresh database gets: categories and the demo catalog.</summary>
    internal async Task<BuyKoDbContext> SeedDemoAsync()
    {
        await using (var db = CreateContext(_testsConnectionString))
        {
            Truncate(db);
            db.Categories.AddRange(ReferenceData.Categories());
            await db.SaveChangesAsync();
            await DemoSeeder.SeedAsync(db);
            ResetIdentities(db);
        }

        return NewContext();
    }

    /// <summary>A fresh context on the tests database, e.g. to check what the code under test has written.</summary>
    internal BuyKoDbContext NewContext() => Track(CreateContext(_testsConnectionString));

    /// <summary>Creates the database if it does not exist yet and applies the migrations.</summary>
    private static async Task<string> PrepareAsync(NpgsqlConnectionStringBuilder server, string database)
    {
        if (!database.EndsWith("_tests", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Refusing to use '{database}' for tests: the name must end with '_tests'.");
        }

        await using (var connection = new NpgsqlConnection(server.ConnectionString))
        {
            await connection.OpenAsync();
            await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
            exists.Parameters.AddWithValue("name", database);
            if (await exists.ExecuteScalarAsync() is null)
            {
                // CREATE DATABASE takes no parameters; the name is ours, built above, never user input.
                await using var create = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", connection);
                await create.ExecuteNonQueryAsync();
            }
        }

        var connectionString = new NpgsqlConnectionStringBuilder(server.ConnectionString) { Database = database }.ConnectionString;
        await using var db = CreateContext(connectionString);
        await db.Database.MigrateAsync();
        return connectionString;
    }

    private static BuyKoDbContext CreateContext(string connectionString)
    {
        var database = new NpgsqlConnectionStringBuilder(connectionString).Database;
        if (database is null || !database.EndsWith("_tests", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Refusing to open '{database}' from tests: the name must end with '_tests'.");
        }

        var options = new DbContextOptionsBuilder<BuyKoDbContext>();
        options.UseBuyKoPostgres(connectionString);
        return new BuyKoDbContext(options.Options);
    }

    private static void Truncate(BuyKoDbContext db) =>
        db.Database.ExecuteSqlRaw(
            "TRUNCATE saved_cart_items, saved_carts, cart_items, offers, sync_runs, products, brands, stores, users, categories RESTART IDENTITY CASCADE");

    /// <summary>Rows inserted with explicit ids do not move the identity; the code under test may insert more.</summary>
    private static void ResetIdentities(BuyKoDbContext db)
    {
        foreach (var table in new[] { "categories", "stores", "products" })
        {
            DemoSeeder.ResetIdentityAsync(db, table, CancellationToken.None).GetAwaiter().GetResult();
        }
    }

    private T Track<T>(T disposable)
        where T : IDisposable
    {
        _disposables.Add(disposable);
        return disposable;
    }
}

/// <summary>Tests that use PostgreSQL. They share one <see cref="DatabaseFixture"/> and run one at a time.</summary>
[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Database";
}
