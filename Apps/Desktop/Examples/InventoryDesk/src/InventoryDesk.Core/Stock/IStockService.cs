namespace InventoryDesk.Core.Stock;

/// <summary>What the screens may do with stock. Throws <see cref="Common.BusinessRuleException"/> when a rule is broken.</summary>
public interface IStockService
{
    /// <summary>Adds <paramref name="quantity"/> to the product's stock. Returns the new quantity on hand.</summary>
    Task<int> ReceiveAsync(int productId, int quantity, string? note, CancellationToken ct = default);

    /// <summary>Takes <paramref name="quantity"/> out of stock; refused when that is more than is on hand. Returns the new quantity.</summary>
    Task<int> IssueAsync(int productId, int quantity, string? note, CancellationToken ct = default);

    /// <summary>The product's latest movements, newest first.</summary>
    Task<IReadOnlyList<StockMovement>> HistoryAsync(int productId, CancellationToken ct = default);
}
