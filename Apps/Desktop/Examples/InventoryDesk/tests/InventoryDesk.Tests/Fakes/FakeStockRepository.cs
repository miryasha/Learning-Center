using InventoryDesk.Core.Stock;

namespace InventoryDesk.Tests.Fakes;

/// <summary>Stock movements in a list, changing the quantities held by a <see cref="FakeProductRepository"/>.</summary>
public sealed class FakeStockRepository(FakeProductRepository products) : IStockRepository
{
    public List<StockMovement> Movements { get; } = [];

    public Task<int?> RecordAsync(StockMovement movement, CancellationToken ct = default)
    {
        var product = products.Stored(movement.ProductId);
        if (product is null || product.Quantity + movement.Change < 0)
            return Task.FromResult<int?>(null);

        product.Quantity += movement.Change;
        movement.Id = Movements.Count + 1;
        Movements.Add(movement);
        return Task.FromResult<int?>(product.Quantity);
    }

    public Task<IReadOnlyList<StockMovement>> ListForProductAsync(int productId, int take, CancellationToken ct = default)
    {
        IReadOnlyList<StockMovement> result = Movements
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.OccurredAtUtc)
            .ThenByDescending(m => m.Id)
            .Take(take)
            .ToList();
        return Task.FromResult(result);
    }
}
