using BuyKo.Services.Categories;
using BuyKo.Services.Products;
using BuyKo.Services.Stores;
using Microsoft.Extensions.DependencyInjection;

namespace BuyKo.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the business logic layer. Requires the data layer (AddBuyKoData).</summary>
    public static IServiceCollection AddBuyKoServices(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IStoreService, StoreService>();
        services.AddScoped<IProductService, ProductService>();

        return services;
    }
}
