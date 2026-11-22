using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuyKo.Data.Database.Configurations;

internal sealed class StoreConfiguration : IEntityTypeConfiguration<StoreEntity>
{
    public void Configure(EntityTypeBuilder<StoreEntity> builder)
    {
        builder.ToTable("stores");
        builder.HasIndex(s => s.Code).IsUnique();
    }
}

internal sealed class OfferConfiguration : IEntityTypeConfiguration<OfferEntity>
{
    public void Configure(EntityTypeBuilder<OfferEntity> builder)
    {
        builder.ToTable("offers", table =>
        {
            table.HasCheckConstraint("ck_offers_match_status", $"match_status IN ({LowercaseEnumConverter<MatchStatus>.SqlValues()})");
            table.HasCheckConstraint("ck_offers_pack_size_unit", $"pack_size_unit IN ({LowercaseEnumConverter<PackUnit>.SqlValues()})");
            table.HasCheckConstraint("ck_offers_match_score", "match_score BETWEEN 0 AND 1");
        });

        builder.Property(o => o.PackSizeValue).HasPrecision(10, 3);
        builder.Property(o => o.MatchScore).HasPrecision(4, 3);

        builder.HasOne(o => o.Store).WithMany().HasForeignKey(o => o.StoreId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CategoryEntity>().WithMany().HasForeignKey(o => o.CategoryId).OnDelete(DeleteBehavior.Restrict);

        // A wrong match is undone by deleting the product; the store's data stays and waits for matching again.
        builder.HasOne<ProductEntity>().WithMany(p => p.Offers).HasForeignKey(o => o.ProductId).OnDelete(DeleteBehavior.SetNull);

        // The worker upserts by it.
        builder.HasIndex(o => new { o.StoreId, o.ExternalId }).IsUnique();
        builder.HasIndex(o => o.ProductId);

        // The matching queue.
        builder.HasIndex(o => o.MatchStatus).HasFilter("match_status = 'pending'");
    }
}

internal sealed class SyncRunConfiguration : IEntityTypeConfiguration<SyncRunEntity>
{
    public void Configure(EntityTypeBuilder<SyncRunEntity> builder)
    {
        builder.ToTable("sync_runs", table => table.HasCheckConstraint(
            "ck_sync_runs_status", $"status IN ({LowercaseEnumConverter<SyncRunStatus>.SqlValues()})"));

        builder.HasOne<StoreEntity>().WithMany().HasForeignKey(r => r.StoreId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(r => new { r.StoreId, r.StartedAt });
    }
}
