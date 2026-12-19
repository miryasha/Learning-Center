using InventoryDesk.Core.Common;
using InventoryDesk.Core.Products;

namespace InventoryDesk.Core.Stock;

/// <summary>The stock rules: quantities are positive, and you cannot issue more than is on hand.</summary>
public sealed class StockService(IProductRepository products, IStockRepository stock, IClock clock) : IStockService
{
    public const int NoteMaxLength = 200;
    public const int HistorySize = 50;

    public Task<int> ReceiveAsync(int productId, int quantity, string? note, CancellationToken ct = default)
        => MoveAsync(productId, quantity, note, issuing: false, ct);

    public Task<int> IssueAsync(int productId, int quantity, string? note, CancellationToken ct = default)
        => MoveAsync(productId, quantity, note, issuing: true, ct);

    public Task<IReadOnlyList<StockMovement>> HistoryAsync(int productId, CancellationToken ct = default)
        => stock.ListForProductAsync(productId, HistorySize, ct);

    private async Task<int> MoveAsync(int productId, int quantity, string? note, bool issuing, CancellationToken ct)
    {
        if (quantity <= 0)
            throw new BusinessRuleException("Enter a quantity greater than zero.");

        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note?.Length > NoteMaxLength)
            throw new BusinessRuleException($"The note can be at most {NoteMaxLength} characters.");

        var product = await products.FindAsync(productId, ct)
            ?? throw new BusinessRuleException("This product no longer exists. Reload the list.");

        if (issuing && quantity > product.Quantity)
            throw new BusinessRuleException(
                $"Only {product.Quantity} of {product.Sku} on hand: you cannot issue {quantity}.");

        var newQuantity = await stock.RecordAsync(new StockMovement
        {
            ProductId = productId,
            Change = issuing ? -quantity : quantity,
            Note = note,
            OccurredAtUtc = clock.UtcNow,
        }, ct);

        return newQuantity
            ?? throw new BusinessRuleException("The stock changed while you were working. Reload and try again.");
    }
}
