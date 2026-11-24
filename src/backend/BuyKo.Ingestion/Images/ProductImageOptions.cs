namespace BuyKo.Ingestion.Images;

/// <summary>
/// Section "Ingestion:Images" of the worker's appsettings.json: where product photos come from and where they go.
/// The FTP user name and password come from user secrets or the environment
/// (<c>Ingestion__Images__FtpUsername</c>, <c>Ingestion__Images__FtpPassword</c>), never from the file.
/// </summary>
public sealed class ProductImageOptions
{
    public const string SectionName = "Ingestion:Images";

    /// <summary>
    /// After matching, give a photo to every product that has none. Skipped on a dry run and when FTP is not configured.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Photos for at most this many products per run (each is a download and an upload).</summary>
    public int MaxPerRun { get; set; } = 300;

    /// <summary>A photo is shrunk to fit a square of this many pixels (never enlarged).</summary>
    public int MaxSize { get; set; } = 600;

    /// <summary>WebP quality, 1–100.</summary>
    public int Quality { get; set; } = 80;

    /// <summary>A store's photo larger than this is skipped.</summary>
    public long MaxDownloadBytes { get; set; } = 5 * 1024 * 1024;

    /// <summary>
    /// Stores to take photos from, best first (an in-stock offer wins within the same store). A store must also map
    /// "image" in its config; PetHouse is never here (watermark).
    /// </summary>
    public List<string> SourceStores { get; set; } = [];

    public string? FtpHost { get; set; }

    public int FtpPort { get; set; } = 21;

    /// <summary>
    /// Folder of the site's <c>wwwroot/images</c> as the FTP user sees it: "site1/wwwroot/images" for the plan's root
    /// user, empty for a user whose home is that folder.
    /// </summary>
    public string FtpDirectory { get; set; } = "";

    public string? FtpUsername { get; set; }

    public string? FtpPassword { get; set; }

    /// <summary>Everything needed to upload; without it the photo step is skipped with a warning.</summary>
    public bool HasFtp =>
        !string.IsNullOrWhiteSpace(FtpHost) && !string.IsNullOrWhiteSpace(FtpUsername) && !string.IsNullOrEmpty(FtpPassword);
}
