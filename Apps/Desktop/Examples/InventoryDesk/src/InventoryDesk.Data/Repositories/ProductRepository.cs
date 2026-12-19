using InventoryDesk.Core.Products;
using Microsoft.EntityFrameworkCore;

namespace InventoryDesk.Data.Repositories;

/// <summary>
/// Core's IProductRepository, implemented with EF Core and one short-lived context per call.
/// Every method passes the caller's CancellationToken on to EF Core, so a canceled screen stops its query too.
/// </summary>
public sealed class ProductRepository(IDbContextFactory<AppDbContext> factory) : IProductRepository
{
    public async Task<Product?> FindAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<bool> SkuExistsAsync(string sku, int exceptId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Products.AnyAsync(p => p.Sku == sku && p.Id != exceptId, ct);
    }

    public async Task<Product> AddAsync(Product product, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return product;   // EF Core filled in the new Id
    }

    public async Task<bool> UpdateDetailsAsync(Product product, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(product);
        await using var db = await factory.CreateDbContextAsync(ct);

        // One UPDATE statement for exactly the columns the editor owns. Quantity is left alone on purpose.
        var rows = await db.Products
            .Where(p => p.Id == product.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Name, product.Name)
                .SetProperty(p => p.Sku, product.Sku)
                .SetProperty(p => p.ReorderLevel, product.ReorderLevel), ct);
        return rows == 1;
    }
}
