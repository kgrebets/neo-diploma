using System.Net;
using BuyKo.Data;
using BuyKo.Ingestion.Crawling;
using BuyKo.Ingestion.Fetching;
using BuyKo.Ingestion.Images;
using BuyKo.Ingestion.Importing;
using BuyKo.Ingestion.Matching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuyKo.Ingestion;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Crawling, the database import and matching. The database (connection string <c>ConnectionStrings:BuyKo</c>)
    /// is only opened by <see cref="StoreImporter"/> and <see cref="OfferMatchingRunner"/>; crawling alone works without it.
    /// </summary>
    public static IServiceCollection AddBuyKoIngestion(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<RequestThrottle>();

        services.AddHttpClient<IPageFetcher, PageFetcher>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(PageFetcher.UserAgent);
                client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("uk-UA,uk;q=0.9");
            })
            // Compressed pages: about 10 times less traffic for the store and for us.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            });

        services.AddTransient<IFileFetcher>(provider => (PageFetcher)provider.GetRequiredService<IPageFetcher>());
        services.AddTransient<CatalogCrawler>();

        services.AddBuyKoData();
        services.AddScoped<StoreImporter>();
        services.AddScoped<OfferMatchingRunner>();

        services.AddOptions<ProductImageOptions>().BindConfiguration(ProductImageOptions.SectionName);
        services.AddScoped<IImageStore, FtpImageStore>();
        services.AddScoped<ProductImageRunner>();
        return services;
    }
}
