using InventoryDesk.Core.Stock;
using Microsoft.EntityFrameworkCore;

namespace InventoryDesk.Data.Repositories;

/// <summary>Core's IStockRepository: a movement and the quantity change are saved together or not at all.</summary>
public sealed class StockRepository(IDbContextFactory<AppDbContext> factory) : IStockRepository
{
    public async Task<int?> RecordAsync(StockMovement movement, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(movement);
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // The WHERE clause is the safety net: the row is only changed if stock stays at zero or above.
        var change = movement.Change;
        var rows = await db.Products
            .Where(p => p.Id == movement.ProductId && p.Quantity + change >= 0)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Quantity, p => p.Quantity + change), ct);
        if (rows == 0)
            return null;   // the transaction is rolled back when it is disposed without a commit

        db.StockMovements.Add(movement);
        await db.SaveChangesAsync(ct);

        var quantity = await db.Products.Where(p => p.Id == movement.ProductId).Select(p => p.Quantity).SingleAsync(ct);
        await transaction.CommitAsync(ct);
        return quantity;
    }

    public async Task<IReadOnlyList<StockMovement>> ListForProductAsync(int productId, int take, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.StockMovements.AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.OccurredAtUtc)
            .ThenByDescending(m => m.Id)
            .Take(take)
            .ToListAsync(ct);
    }
}
