using InventoryDesk.Core.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryDesk.Data.Configurations;

/// <summary>How a Product maps to the Products table. Keeps database details out of the Core entity.</summary>
public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Property(p => p.Name).IsRequired().HasMaxLength(ProductService.NameMaxLength);
        builder.Property(p => p.Sku).IsRequired().HasMaxLength(ProductService.SkuMaxLength);

        // The service checks for duplicates to give a friendly message; this index is the guarantee.
        builder.HasIndex(p => p.Sku).IsUnique();
    }
}
