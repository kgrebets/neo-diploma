using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuyKo.Data.Database.Configurations;

internal sealed class SavedCartConfiguration : IEntityTypeConfiguration<SavedCartEntity>
{
    public void Configure(EntityTypeBuilder<SavedCartEntity> builder)
    {
        builder.ToTable("saved_carts");

        builder.HasOne<UserEntity>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(c => c.Items).WithOne().HasForeignKey(i => i.SavedCartId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => new { c.UserId, c.CreatedAt });
    }
}

internal sealed class SavedCartItemConfiguration : IEntityTypeConfiguration<SavedCartItemEntity>
{
    public void Configure(EntityTypeBuilder<SavedCartItemEntity> builder)
    {
        builder.ToTable("saved_cart_items", table =>
            table.HasCheckConstraint("ck_saved_cart_items_quantity", "quantity BETWEEN 1 AND 99"));

        builder.HasKey(i => new { i.SavedCartId, i.ProductId });

        // A product merged into a duplicate by the worker disappears from saved carts (docs/database.md).
        builder.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Cascade);
    }
}
