using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.DbServices;

internal sealed class OfferImportDbService(BuyKoDbContext db) : IOfferImportDbService
{
    public async Task<StoreEntity> UpsertStoreAsync(string code, string name, string websiteUrl, CancellationToken ct = default)
    {
        var store = await db.Stores.FirstOrDefaultAsync(s => s.Code == code, ct);
        if (store is null)
        {
            store = new StoreEntity { Code = code, Name = name, WebsiteUrl = websiteUrl };
            db.Stores.Add(store);
        }
        else
        {
            store.Name = name;
            store.WebsiteUrl = websiteUrl;
        }

        await db.SaveChangesAsync(ct);
        return store;
    }

    public Task<int?> FindCategoryIdAsync(string slug, CancellationToken ct = default) =>
        db.Categories.Where(c => c.Slug == slug).Select(c => (int?)c.Id).FirstOrDefaultAsync(ct);

    public async Task<SyncRunEntity> StartRunAsync(int storeId, DateTimeOffset startedAt, CancellationToken ct = default)
    {
        var run = new SyncRunEntity { StoreId = storeId, StartedAt = startedAt };
        db.SyncRuns.Add(run);
        await db.SaveChangesAsync(ct);
        return run;
    }

    public async Task<OfferUpsertCounts> UpsertOffersAsync(
        int storeId, int categoryId, IReadOnlyList<OfferImport> offers, DateTimeOffset seenAt, CancellationToken ct = default)
    {
        var imports = offers
            .GroupBy(o => o.ExternalId, StringComparer.Ordinal)
            .Select(g => g.Last())
            .ToList();
        var ids = imports.Select(o => o.ExternalId).ToArray();
        var known = await db.Offers
            .Where(o => o.StoreId == storeId && ids.Contains(o.ExternalId))
            .ToDictionaryAsync(o => o.ExternalId, StringComparer.Ordinal, ct);

        int created = 0, changed = 0;
        foreach (var import in imports)
        {
            if (!known.TryGetValue(import.ExternalId, out var offer))
            {
                offer = new OfferEntity
                {
                    StoreId = storeId,
                    ExternalId = import.ExternalId,
                    CategoryId = categoryId,
                    Title = import.Title,
                    Url = import.Url,
                    Price = import.Price,
                    InStock = import.InStock,
                    FirstSeenAt = seenAt,
                    LastSeenAt = seenAt,
                };
                db.Offers.Add(offer);
                created++;
            }
            else if (offer.Price != import.Price || offer.OldPrice != import.OldPrice || offer.InStock != import.InStock)
            {
                changed++;
            }

            // A different pack size is a different product: the old match no longer holds.
            if (offer.ProductId is not null
                && (offer.PackSizeValue != import.PackSizeValue || offer.PackSizeUnit != import.PackSizeUnit))
            {
                offer.ProductId = null;
                offer.MatchStatus = MatchStatus.Pending;
                offer.MatchScore = null;
            }

            offer.ExternalProductId = import.ExternalProductId;
            offer.Title = import.Title;
            offer.Brand = import.Brand;
            offer.Url = import.Url;
            offer.PackSizeText = import.PackSizeText;
            offer.PackSizeValue = import.PackSizeValue;
            offer.PackSizeUnit = import.PackSizeUnit;
            offer.Price = import.Price;
            offer.OldPrice = import.OldPrice;
            offer.InStock = import.InStock;
            offer.ImageUrl = import.ImageUrl;
            offer.LastSeenAt = seenAt;
        }

        await db.SaveChangesAsync(ct);
        return new OfferUpsertCounts(created, changed);
    }

    public async Task FinishRunAsync(
        SyncRunEntity run, SyncRunStatus status, DateTimeOffset finishedAt, string? error = null, CancellationToken ct = default)
    {
        // A page the database rejected leaves its offers in the change tracker; saving them again would fail again
        // and leave the run "running". Everything else is already saved, so only the run goes from here.
        db.ChangeTracker.Clear();

        // The caller has filled in the counters; Update saves every column even if the run is not tracked here.
        db.SyncRuns.Update(run);
        run.Status = status;
        run.FinishedAt = finishedAt;
        run.Error = error;

        if (status == SyncRunStatus.Succeeded)
        {
            await db.Stores
                .Where(s => s.Id == run.StoreId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastSyncAt, run.StartedAt), ct);
        }

        await db.SaveChangesAsync(ct);
    }
}
