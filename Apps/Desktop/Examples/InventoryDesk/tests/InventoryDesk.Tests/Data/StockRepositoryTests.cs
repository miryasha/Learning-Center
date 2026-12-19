using InventoryDesk.Core.Products;
using InventoryDesk.Core.Stock;
using InventoryDesk.Data.Repositories;

namespace InventoryDesk.Tests.Data;

public sealed class StockRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();
    private readonly ProductRepository _products;
    private readonly StockRepository _stock;

    public StockRepositoryTests()
    {
        _products = new ProductRepository(_database.Factory);
        _stock = new StockRepository(_database.Factory);
    }

    public void Dispose() => _database.Dispose();

    private static StockMovement Move(int productId, int change)
        => new() { ProductId = productId, Change = change, OccurredAtUtc = new DateTime(2026, 3, 2, 9, 0, 0, DateTimeKind.Utc) };

    [Fact]
    public async Task Recording_a_movement_stores_it_and_changes_the_quantity_together()
    {
        var bolt = await _products.AddAsync(new Product { Name = "Bolt", Sku = "AB-100", Quantity = 10 });

        var onHand = await _stock.RecordAsync(Move(bolt.Id, -4));

        Assert.Equal(6, onHand);
        Assert.Equal(6, (await _products.FindAsync(bolt.Id))!.Quantity);
        Assert.Equal(-4, Assert.Single(await _stock.ListForProductAsync(bolt.Id, take: 10)).Change);
    }

    [Fact]
    public async Task A_movement_that_would_go_below_zero_stores_nothing()
    {
        var bolt = await _products.AddAsync(new Product { Name = "Bolt", Sku = "AB-100", Quantity = 3 });

        var onHand = await _stock.RecordAsync(Move(bolt.Id, -4));

        Assert.Null(onHand);
        Assert.Equal(3, (await _products.FindAsync(bolt.Id))!.Quantity);
        Assert.Empty(await _stock.ListForProductAsync(bolt.Id, take: 10));
    }
}
