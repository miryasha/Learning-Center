using InventoryDesk.Core.Common;
using InventoryDesk.Core.Stock;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Stock;

public class StockServiceTests
{
    private readonly FakeProductRepository _products = new();
    private readonly FakeStockRepository _stock;
    private readonly FakeClock _clock = new();
    private readonly StockService _service;

    public StockServiceTests()
    {
        _stock = new FakeStockRepository(_products);
        _service = new StockService(_products, _stock, _clock);
    }

    [Fact]
    public async Task Receiving_adds_to_the_quantity_and_records_when()
    {
        var bolt = _products.Seed("Bolt", "AB-100", quantity: 10);

        var onHand = await _service.ReceiveAsync(bolt.Id, 25, "  PO 4411 ");

        Assert.Equal(35, onHand);
        var movement = Assert.Single(_stock.Movements);
        Assert.Equal(25, movement.Change);
        Assert.Equal("PO 4411", movement.Note);
        Assert.Equal(_clock.UtcNow, movement.OccurredAtUtc);
    }

    [Fact]
    public async Task Issuing_more_than_is_on_hand_is_refused_and_changes_nothing()
    {
        var bolt = _products.Seed("Bolt", "AB-100", quantity: 10);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.IssueAsync(bolt.Id, 11, null));

        Assert.Equal("Only 10 of AB-100 on hand: you cannot issue 11.", ex.Message);
        Assert.Empty(_stock.Movements);
        Assert.Equal(10, _products.All.Single().Quantity);
    }

    [Fact]
    public async Task Issuing_everything_on_hand_leaves_zero()
    {
        var bolt = _products.Seed("Bolt", "AB-100", quantity: 10);

        var onHand = await _service.IssueAsync(bolt.Id, 10, null);

        Assert.Equal(0, onHand);
        Assert.Equal(-10, Assert.Single(_stock.Movements).Change);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task A_quantity_of_zero_or_less_is_refused(int quantity)
    {
        var bolt = _products.Seed("Bolt", "AB-100", quantity: 10);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ReceiveAsync(bolt.Id, quantity, null));
    }

    [Fact]
    public async Task A_product_that_no_longer_exists_is_refused()
        => await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ReceiveAsync(productId: 42, quantity: 1, note: null));

    [Fact]
    public async Task History_lists_the_newest_movement_first()
    {
        var bolt = _products.Seed("Bolt", "AB-100");
        await _service.ReceiveAsync(bolt.Id, 5, "first");
        _clock.UtcNow = _clock.UtcNow.AddHours(1);
        await _service.ReceiveAsync(bolt.Id, 7, "second");

        var history = await _service.HistoryAsync(bolt.Id);

        Assert.Equal(new[] { "second", "first" }, history.Select(m => m.Note));
    }
}
