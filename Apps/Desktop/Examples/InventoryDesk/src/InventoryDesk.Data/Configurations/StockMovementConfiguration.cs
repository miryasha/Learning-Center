using InventoryDesk.Core.Products;
using InventoryDesk.Core.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryDesk.Data.Configurations;

/// <summary>How a StockMovement maps to the StockMovements table.</summary>
public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Property(m => m.Note).HasMaxLength(StockService.NoteMaxLength);

        // Every movement belongs to a product. Restrict: a product with history cannot be deleted by accident.
        builder.HasOne<Product>()
               .WithMany()
               .HasForeignKey(m => m.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

        // The history screen asks for one product's movements, newest first.
        builder.HasIndex(m => new { m.ProductId, m.OccurredAtUtc });
    }
}
