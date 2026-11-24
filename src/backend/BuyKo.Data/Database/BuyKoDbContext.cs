using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuyKo.Data.Database;

/// <summary>
/// EF Core context of the BuyKo PostgreSQL database. Schema: docs/database.md; table settings: <c>Configurations/</c>.
/// Names are snake_case (EFCore.NamingConventions); enums are stored as lower-case text with check constraints.
/// </summary>
internal sealed class BuyKoDbContext(DbContextOptions<BuyKoDbContext> options) : DbContext(options)
{
    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();

    public DbSet<BrandEntity> Brands => Set<BrandEntity>();

    public DbSet<ProductEntity> Products => Set<ProductEntity>();

    public DbSet<StoreEntity> Stores => Set<StoreEntity>();

    public DbSet<OfferEntity> Offers => Set<OfferEntity>();

    public DbSet<SyncRunEntity> SyncRuns => Set<SyncRunEntity>();

    public DbSet<UserEntity> Users => Set<UserEntity>();

    public DbSet<CartItemEntity> CartItems => Set<CartItemEntity>();

    public DbSet<SavedCartEntity> SavedCarts => Set<SavedCartEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BuyKoDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Prices; pack sizes and match scores set their own precision.
        configurationBuilder.Properties<decimal>().HavePrecision(10, 2);

        configurationBuilder.Properties<PackUnit>().HaveConversion<LowercaseEnumConverter<PackUnit>>();
        configurationBuilder.Properties<MatchStatus>().HaveConversion<LowercaseEnumConverter<MatchStatus>>();
        configurationBuilder.Properties<SyncRunStatus>().HaveConversion<LowercaseEnumConverter<SyncRunStatus>>();
        configurationBuilder.Properties<UserRole>().HaveConversion<LowercaseEnumConverter<UserRole>>();
    }
}
