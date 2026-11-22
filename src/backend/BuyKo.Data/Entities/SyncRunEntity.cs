namespace BuyKo.Data.Entities;

/// <summary>One import from a store: when, how it ended and what changed. Table <c>sync_runs</c>.</summary>
public sealed class SyncRunEntity
{
    public int Id { get; set; }

    public required int StoreId { get; set; }

    public required DateTimeOffset StartedAt { get; set; }

    /// <summary>Null while the import runs.</summary>
    public DateTimeOffset? FinishedAt { get; set; }

    public SyncRunStatus Status { get; set; } = SyncRunStatus.Running;

    public int Pages { get; set; }

    /// <summary>Offers found on the pages.</summary>
    public int OffersSeen { get; set; }

    public int OffersCreated { get; set; }

    /// <summary>Offers whose price, old price or availability changed.</summary>
    public int OffersChanged { get; set; }

    public string? Error { get; set; }
}

public enum SyncRunStatus
{
    Running,

    /// <summary>Every catalog was read to its end: <see cref="StoreEntity.LastSyncAt"/> moves to this run.</summary>
    Succeeded,

    /// <summary>Stopped by the page limit (Ingestion:MaxPages): offers were updated, but LastSyncAt stays.</summary>
    Partial,

    Failed,

    /// <summary>The store refused access (401/403, e.g. a bot challenge).</summary>
    Blocked,
}
