using BuyKo.Ingestion.Configuration;

namespace BuyKo.Ingestion.Worker;

/// <summary>
/// Section "Ingestion" of appsettings.json: settings for every store at once.
/// Command-line flags <c>--store</c> and <c>--max-pages</c> override the file for one run.
/// </summary>
public sealed class IngestionOptions
{
    public const string SectionName = "Ingestion";

    /// <summary>Folder with store configs, relative to the app folder.</summary>
    public string StoresPath { get; set; } = "stores";

    /// <summary>Crawl only this store id; all stores when empty.</summary>
    public string? Store { get; set; }

    /// <summary>
    /// Pages to read in every catalog of every store; 0 — the whole catalog
    /// (still no more than <see cref="IngestionLimits.MaxPagesPerCatalog"/>).
    /// </summary>
    public int MaxPages { get; set; }
}
