using BuyKo.Services.Auth;
using BuyKo.Services.Categories;
using BuyKo.Services.Optimization;
using BuyKo.Services.Products;
using BuyKo.Services.SavedCarts;
using BuyKo.Services.Search;
using BuyKo.Services.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuyKo.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the business logic layer. Requires the data layer (AddBuyKoData).</summary>
    public static IServiceCollection AddBuyKoServices(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IStoreService, StoreService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOptimizationService, OptimizationService>();
        services.AddScoped<ISavedCartService, SavedCartService>();

        return services;
    }
}
