using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BuyKo.Data.Database;

/// <summary>
/// Lets <c>dotnet ef</c> build the context without starting the API. The connection string comes from the same places
/// as for the apps: user secrets (<see cref="DatabaseSetup.UserSecretsId"/>), then the environment variable
/// <c>ConnectionStrings__BuyKo</c>.
/// <list type="bullet">
/// <item><c>dotnet ef migrations add &lt;Name&gt; --project src/backend/BuyKo.Data --output-dir Database/Migrations</c> — works without it;</item>
/// <item><c>dotnet ef database update --project src/backend/BuyKo.Data</c> — applies migrations to that database.</item>
/// </list>
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BuyKoDbContext>
{
    // Creating a migration only needs the provider, not a reachable database.
    private const string OfflinePlaceholder = "Host=localhost;Database=buyko";

    public BuyKoDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BuyKoDbContext>();
        options.UseBuyKoPostgres(DatabaseSetup.FindConnectionString(DatabaseSetup.LocalConfiguration()) ?? OfflinePlaceholder);
        return new BuyKoDbContext(options.Options);
    }
}
