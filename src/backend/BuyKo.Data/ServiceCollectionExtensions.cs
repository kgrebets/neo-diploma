using BuyKo.Data.Database;
using BuyKo.Data.DbServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuyKo.Data;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the data layer: the EF Core context (PostgreSQL, connection string <c>ConnectionStrings:BuyKo</c>,
    /// read when the first context is created) and the DB services.
    /// </summary>
    public static IServiceCollection AddBuyKoData(this IServiceCollection services)
    {
        services.AddDbContext<BuyKoDbContext>((provider, options) =>
            options.UseBuyKoPostgres(DatabaseSetup.ConnectionString(provider.GetRequiredService<IConfiguration>())));

        services.AddScoped<ICategoryDbService, CategoryDbService>();
        services.AddScoped<IStoreDbService, StoreDbService>();
        services.AddScoped<IProductDbService, ProductDbService>();
        services.AddScoped<IUserDbService, UserDbService>();
        services.AddScoped<ISavedCartDbService, SavedCartDbService>();
        services.AddScoped<IOfferImportDbService, OfferImportDbService>();
        services.AddScoped<IMatchingDbService, MatchingDbService>();
        services.AddScoped<IProductImageDbService, ProductImageDbService>();

        return services;
    }

    /// <summary>
    /// Applies migrations and seeds the demo catalog when the <c>Database</c> settings ask for it (development).
    /// Call once at startup, before serving requests.
    /// </summary>
    public static Task InitializeBuyKoDatabaseAsync(this IServiceProvider services, CancellationToken ct = default) =>
        DatabaseSetup.InitializeAsync(services, ct);
}
