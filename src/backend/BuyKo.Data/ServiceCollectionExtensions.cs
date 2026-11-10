using BuyKo.Data.DbServices;
using BuyKo.Data.InMemory;
using Microsoft.Extensions.DependencyInjection;

namespace BuyKo.Data;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the data layer (DB services).
    /// Today the "database" is hardcoded in-memory data; later this is where EF Core's DbContext goes.
    /// </summary>
    public static IServiceCollection AddBuyKoData(this IServiceCollection services)
    {
        services.AddSingleton(_ => SeedData.Create());

        services.AddScoped<ICategoryDbService, CategoryDbService>();
        services.AddScoped<IStoreDbService, StoreDbService>();
        services.AddScoped<IProductDbService, ProductDbService>();
        services.AddScoped<IUserDbService, UserDbService>();

        return services;
    }
}
