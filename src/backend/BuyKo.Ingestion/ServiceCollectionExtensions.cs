using System.Net;
using BuyKo.Ingestion.Crawling;
using BuyKo.Ingestion.Fetching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuyKo.Ingestion;

public static class ServiceCollectionExtensions
{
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

        services.AddTransient<CatalogCrawler>();
        return services;
    }
}
