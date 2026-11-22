using BuyKo.Data.Entities;
using BuyKo.Data.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuyKo.Data.Database.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<CategoryEntity>
{
    public void Configure(EntityTypeBuilder<CategoryEntity> builder)
    {
        builder.ToTable("categories");
        builder.HasIndex(c => c.Slug).IsUnique();

        // Reference data: the same in every environment, inserted by the migration.
        builder.HasData(ReferenceData.Categories());
    }
}

internal sealed class BrandConfiguration : IEntityTypeConfiguration<BrandEntity>
{
    public void Configure(EntityTypeBuilder<BrandEntity> builder)
    {
        builder.ToTable("brands");
        builder.HasIndex(b => b.Name).IsUnique();
        builder.HasIndex(b => b.Slug).IsUnique();
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<ProductEntity>
{
    public void Configure(EntityTypeBuilder<ProductEntity> builder)
    {
        builder.ToTable("products", table => table.HasCheckConstraint(
            "ck_products_pack_size_unit", $"pack_size_unit IN ({LowercaseEnumConverter<PackUnit>.SqlValues()})"));

        builder.Property(p => p.PackSizeValue).HasPrecision(10, 3);

        builder.HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Brand).WithMany().HasForeignKey(p => p.BrandId).OnDelete(DeleteBehavior.Restrict);

        // jsonb: [{"Name":"Тип корму","Value":"Сухий"}, …] in display order; only shown, never filtered on.
        builder.ComplexCollection(p => p.Attributes, attributes => attributes.ToJson());

        // The same pack size of a product line cannot be created twice.
        builder.HasIndex(p => new { p.BrandId, p.LineKey, p.PackSizeValue, p.PackSizeUnit })
            .IsUnique()
            .HasFilter("line_key IS NOT NULL");

        // Fuzzy search by name (pg_trgm).
        builder.HasIndex(p => p.Name).HasMethod("gin").HasOperators("gin_trgm_ops");
    }
}
