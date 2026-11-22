using System.Net.Sockets;
using BuyKo.Data.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BuyKo.Data.Database;

/// <summary>
/// Connection, migrations and demo data. The connection string is <c>ConnectionStrings:BuyKo</c>: in development it lives
/// in user secrets (shared by the API, the worker, <c>dotnet ef</c> and the tests), on a server in the environment
/// variable <c>ConnectionStrings__BuyKo</c>. Both the Npgsql form ("Host=…;Username=…") and the URL form
/// ("postgresql://user:password@host/db?sslmode=require", as Neon shows it) are accepted.
/// </summary>
internal static class DatabaseSetup
{
    public const string ConnectionStringName = "BuyKo";

    /// <summary>The same value as &lt;UserSecretsId&gt; in src/backend/Directory.Build.props.</summary>
    public const string UserSecretsId = "buyko-backend";

    public const string MissingConnectionStringHelp =
        "Connection string 'ConnectionStrings:BuyKo' is not set. Put it into user secrets: " +
        "dotnet user-secrets set \"ConnectionStrings:BuyKo\" \"<connection string>\" --project src/backend/BuyKo.Api " +
        "(see README), or set the environment variable ConnectionStrings__BuyKo.";

    public static DbContextOptionsBuilder UseBuyKoPostgres(this DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(Normalize(connectionString)).UseSnakeCaseNamingConvention();

    public static string ConnectionString(IConfiguration configuration) =>
        FindConnectionString(configuration) ?? throw new InvalidOperationException(MissingConnectionStringHelp);

    public static string? FindConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString(ConnectionStringName) is { Length: > 0 } value ? value : null;

    /// <summary>Configuration of a developer machine outside an app (dotnet ef, tests): user secrets, then environment variables.</summary>
    public static IConfiguration LocalConfiguration() =>
        new ConfigurationBuilder().AddUserSecrets(UserSecretsId).AddEnvironmentVariables().Build();

    /// <summary>A "postgres://" or "postgresql://" URL becomes an Npgsql connection string; anything else is returned as is.</summary>
    public static string Normalize(string connectionString)
    {
        var text = connectionString.Trim();
        if (!text.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !text.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        var url = new Uri(text);
        var user = url.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = url.Host,
            Port = url.Port > 0 ? url.Port : 5432,
            Database = Uri.UnescapeDataString(url.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(user[0]),
        };

        if (user.Length > 1)
        {
            builder.Password = Uri.UnescapeDataString(user[1]);
        }

        foreach (var pair in url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            var value = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "";
            switch (Uri.UnescapeDataString(parts[0]).ToLowerInvariant())
            {
                case "sslmode":
                    builder.SslMode = Enum.Parse<SslMode>(value.Replace("-", "", StringComparison.Ordinal), ignoreCase: true);
                    break;
                case "channel_binding":
                    builder.ChannelBinding = Enum.Parse<ChannelBinding>(value, ignoreCase: true);
                    break;
            }
        }

        return builder.ConnectionString;
    }

    /// <summary>
    /// <c>Database:MigrateOnStartup</c> applies pending migrations, <c>Database:SeedDemoData</c> fills an empty database
    /// with the demo catalog. Both are off unless set (the API tests turn them on for their own database).
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var migrate = IsOn(configuration, "Database:MigrateOnStartup");
        var seed = IsOn(configuration, "Database:SeedDemoData");
        if (!migrate && !seed)
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BuyKoDbContext>();

        try
        {
            if (migrate)
            {
                await db.Database.MigrateAsync(ct);
            }

            if (seed)
            {
                await DemoSeeder.SeedAsync(db, ct);
            }
        }
        catch (NpgsqlException ex) when (ex.InnerException is SocketException)
        {
            var target = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
            throw new InvalidOperationException(
                $"Cannot connect to PostgreSQL at {target.Host}:{target.Port}. Check the connection string and the network.", ex);
        }
    }

    private static bool IsOn(IConfiguration configuration, string key) =>
        bool.TryParse(configuration[key], out var value) && value;
}
