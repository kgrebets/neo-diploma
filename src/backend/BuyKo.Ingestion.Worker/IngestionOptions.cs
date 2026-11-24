using BuyKo.Ingestion.Configuration;
using Images = BuyKo.Ingestion.Images;

namespace BuyKo.Ingestion.Worker;

/// <summary>
/// Section "Ingestion" of appsettings.json: settings for every store at once.
/// Command-line flags <c>--store</c>, <c>--max-pages</c>, <c>--dry-run true</c>, <c>--match-only true</c>,
/// <c>--images false</c>, <c>--images-only true</c> and <c>--images-max N</c> override the file for one run.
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

    /// <summary>
    /// Only crawl and print, no database: for checking a new or changed store config.
    /// Without it the offers go to the database (connection string <c>ConnectionStrings:BuyKo</c>) and get matched.
    /// </summary>
    public bool DryRun { get; set; }

    /// <summary>
    /// No crawling: only match waiting offers and tidy the catalog (merges, names, line keys) — e.g. after the matching
    /// rules have changed.
    /// </summary>
    public bool MatchOnly { get; set; }

    /// <summary>No crawling and no matching: only the photo step, e.g. to fill photos in faster than one batch a night.</summary>
    public bool ImagesOnly { get; set; }

    /// <summary>
    /// Photos for at most this many products in this run; empty — <c>Ingestion:Images:MaxPerRun</c>
    /// (<see cref="Images.ProductImageOptions"/>; the step itself is switched by <c>Ingestion:Images:Enabled</c>).
    /// </summary>
    public int? ImagesMax { get; set; }
}
