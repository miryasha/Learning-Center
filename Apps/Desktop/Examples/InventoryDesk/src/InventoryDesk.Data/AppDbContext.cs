using InventoryDesk.Core.Products;
using InventoryDesk.Core.Stock;
using Microsoft.EntityFrameworkCore;

namespace InventoryDesk.Data;

/// <summary>
/// The EF Core context: one DbSet per entity. The mapping of each entity lives in its own class under Configurations/.
/// Never keep one alive: repositories create a short-lived context per call from IDbContextFactory.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
