using InventoryDesk.Core.Products;
using Microsoft.EntityFrameworkCore;

namespace InventoryDesk.Data.Repositories;

/// <summary>
/// The product list's read side (CQRS-lite): one SELECT of exactly the columns the grid shows, straight into
/// <see cref="ProductRow"/>. No entities, no change tracking, no rules: those are for changes, through the service.
/// </summary>
public sealed class ProductQueries(IDbContextFactory<AppDbContext> factory) : IProductQueries
{
    public async Task<IReadOnlyList<ProductRow>> ListAsync(string? search, bool lowStockOnly, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var query = db.Products.AsNoTracking();

        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            // LIKE ignores case in SQLite (for A-Z). Escape the user's % and _ so they are matched literally.
            var pattern = "%" + search.Replace("\\", "\\\\", StringComparison.Ordinal)
                                      .Replace("%", "\\%", StringComparison.Ordinal)
                                      .Replace("_", "\\_", StringComparison.Ordinal) + "%";
            query = query.Where(p => EF.Functions.Like(p.Name, pattern, "\\") || EF.Functions.Like(p.Sku, pattern, "\\"));
        }

        if (lowStockOnly)
            query = query.Where(p => p.Quantity <= p.ReorderLevel);   // Product.IsLow, as SQL: the columns, not a C# method

        return await query
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Sku)
            .Select(p => new ProductRow(p.Id, p.Sku, p.Name, p.Quantity, p.ReorderLevel))
            .ToListAsync(ct);
    }
}
