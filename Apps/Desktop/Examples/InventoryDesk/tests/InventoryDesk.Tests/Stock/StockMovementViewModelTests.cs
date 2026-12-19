using InventoryDesk.App.Products;
using InventoryDesk.App.Services;
using InventoryDesk.App.Stock;
using InventoryDesk.Core.Products;
using InventoryDesk.Core.Stock;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Stock;

public sealed class StockMovementViewModelTests : IDisposable
{
    private readonly FakeProductRepository _products = new();
    private readonly FakeNavigationService _navigation = new();
    private readonly TempFolder _folder = new();
    private readonly StockMovementViewModel _screen;

    public StockMovementViewModelTests()
    {
        var productService = new ProductService(_products);
        var stockService = new StockService(_products, new FakeStockRepository(_products), new FakeClock());
        var settings = new UserSettingsStore(_folder.AppPaths);
        _navigation.Register(() => new ProductListViewModel(new FakeProductQueries(_products), _navigation, settings)
        {
            SearchDelay = TimeSpan.Zero,
        });
        _screen = new StockMovementViewModel(stockService, productService, _navigation);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Issuing_too_many_shows_the_rule_and_keeps_the_quantity()
    {
        var washer = _products.Seed("Washer", "AB-220", quantity: 12, reorderLevel: 40);
        await _screen.LoadAsync(washer.Id);

        _screen.Amount = 13;
        await _screen.IssueCommand.ExecuteAsync(null);

        Assert.Equal("Only 12 of AB-220 on hand: you cannot issue 13.", _screen.Error);
        Assert.Equal(12, _screen.OnHand);
        Assert.Empty(_screen.History);
    }

    [Fact]
    public async Task Receiving_updates_on_hand_the_history_and_the_low_stock_flag()
    {
        var washer = _products.Seed("Washer", "AB-220", quantity: 12, reorderLevel: 40);
        await _screen.LoadAsync(washer.Id);
        Assert.True(_screen.IsLowStock);

        _screen.Amount = 100;
        _screen.Note = "Delivery 7781";
        await _screen.ReceiveCommand.ExecuteAsync(null);

        Assert.Null(_screen.Error);
        Assert.Equal(112, _screen.OnHand);
        Assert.False(_screen.IsLowStock);
        Assert.Equal("Received 100. On hand: 112.", _screen.Message);
        Assert.Equal("Delivery 7781", Assert.Single(_screen.History).Note);
        Assert.Equal("", _screen.Note);
    }
}
