using BuyKo.Data.Entities;

namespace BuyKo.Data.DbServices;

/// <summary>
/// What the worker writes: stores, import runs (<c>sync_runs</c>) and offers (<c>offers</c>, upsert by store and external id).
/// </summary>
public interface IOfferImportDbService
{
    /// <summary>The store with this <paramref name="code"/>, created or updated with the name and website from its config.</summary>
    Task<StoreEntity> UpsertStoreAsync(string code, string name, string websiteUrl, CancellationToken ct = default);

    /// <summary>Id of the category with this slug, or null.</summary>
    Task<int?> FindCategoryIdAsync(string slug, CancellationToken ct = default);

    /// <summary>Opens a run with status <see cref="SyncRunStatus.Running"/>.</summary>
    Task<SyncRunEntity> StartRunAsync(int storeId, DateTimeOffset startedAt, CancellationToken ct = default);

    /// <summary>
    /// Inserts new offers (waiting for matching) and updates known ones; every offer gets
    /// <see cref="OfferEntity.LastSeenAt"/> = <paramref name="seenAt"/>. A matched offer whose pack size changed goes back
    /// to matching. The same external id twice in <paramref name="offers"/>: the last one wins.
    /// </summary>
    Task<OfferUpsertCounts> UpsertOffersAsync(
        int storeId, int categoryId, IReadOnlyList<OfferImport> offers, DateTimeOffset seenAt, CancellationToken ct = default);

    /// <summary>
    /// Closes the run. <see cref="SyncRunStatus.Succeeded"/> also sets the store's <see cref="StoreEntity.LastSyncAt"/>
    /// to the run start, so offers not seen in this run stop being current.
    /// </summary>
    Task FinishRunAsync(SyncRunEntity run, SyncRunStatus status, DateTimeOffset finishedAt, string? error = null, CancellationToken ct = default);
}

/// <summary>One offer as the worker found it in a store catalog.</summary>
/// <param name="ImageUrl">The store's photo of the product (absolute URL), when the store config maps one.</param>
public sealed record OfferImport(
    string ExternalId,
    string? ExternalProductId,
    string Title,
    string? Brand,
    string Url,
    string? PackSizeText,
    decimal? PackSizeValue,
    PackUnit? PackSizeUnit,
    decimal Price,
    decimal? OldPrice,
    bool InStock,
    string? ImageUrl = null);

/// <param name="Created">New offers.</param>
/// <param name="Changed">Known offers whose price, old price or availability changed.</param>
public sealed record OfferUpsertCounts(int Created, int Changed);
