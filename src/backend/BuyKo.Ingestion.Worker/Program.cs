using System.Text;
using BuyKo.Ingestion;
using BuyKo.Ingestion.Images;
using BuyKo.Ingestion.Worker;

// Cyrillic in any Windows console.
Console.OutputEncoding = Encoding.UTF8;

// The app folder, not the current one: stores/ and appsettings.json are found wherever `dotnet run` is called from.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

builder.Configuration.AddCommandLine(args, new Dictionary<string, string>
{
    ["--store"] = $"{IngestionOptions.SectionName}:{nameof(IngestionOptions.Store)}",
    ["--max-pages"] = $"{IngestionOptions.SectionName}:{nameof(IngestionOptions.MaxPages)}",
    ["--dry-run"] = $"{IngestionOptions.SectionName}:{nameof(IngestionOptions.DryRun)}",
    ["--match-only"] = $"{IngestionOptions.SectionName}:{nameof(IngestionOptions.MatchOnly)}",
    ["--images"] = $"{ProductImageOptions.SectionName}:{nameof(ProductImageOptions.Enabled)}",
    ["--images-only"] = $"{IngestionOptions.SectionName}:{nameof(IngestionOptions.ImagesOnly)}",
    ["--images-max"] = $"{IngestionOptions.SectionName}:{nameof(IngestionOptions.ImagesMax)}",
});

builder.Logging.AddSimpleConsole(o =>
{
    o.SingleLine = true;
    o.TimestampFormat = "HH:mm:ss ";
});

builder.Services
    .AddOptions<IngestionOptions>()
    .Bind(builder.Configuration.GetSection(IngestionOptions.SectionName))
    .Validate(o => o.MaxPages >= 0, "Ingestion:MaxPages must be 0 (the whole catalog) or more.")
    .Validate(o => o.ImagesMax is null or >= 0, "Ingestion:ImagesMax must be 0 or more.")
    .ValidateOnStart();

builder.Services.AddBuyKoIngestion();
builder.Services.AddHostedService<CatalogCrawlWorker>();

await builder.Build().RunAsync();
