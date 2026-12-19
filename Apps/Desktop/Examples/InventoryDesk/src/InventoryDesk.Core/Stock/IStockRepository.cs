namespace InventoryDesk.Core.Stock;

/// <summary>Stored stock movements. Implemented in the Data project.</summary>
public interface IStockRepository
{
    /// <summary>
    /// Stores the movement and changes the product's quantity by <see cref="StockMovement.Change"/>, in one transaction:
    /// either both happen or neither does. Returns the new quantity on hand, or <c>null</c> (and stores nothing) when the
    /// product is gone or the change would take its stock below zero. The service checks first; this is the safety net
    /// for the day two people issue the same stock at the same moment.
    /// </summary>
    Task<int?> RecordAsync(StockMovement movement, CancellationToken ct = default);

    /// <summary>The product's newest movements first, at most <paramref name="take"/> of them.</summary>
    Task<IReadOnlyList<StockMovement>> ListForProductAsync(int productId, int take, CancellationToken ct = default);
}
