using InventoryDesk.Core.Common;
using InventoryDesk.Core.Products;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Products;

/// <summary>One test per product rule. No database: the fake repository keeps products in a list.</summary>
public class ProductServiceTests
{
    private readonly FakeProductRepository _repository = new();
    private readonly ProductService _service;

    public ProductServiceTests() => _service = new ProductService(_repository);

    [Fact]
    public async Task Save_stores_a_valid_new_product_and_gives_it_an_id()
    {
        var saved = await _service.SaveAsync(new Product { Name = "Hex bolt M8", Sku = "AB-100", Quantity = 240, ReorderLevel = 50 });

        Assert.NotEqual(0, saved.Id);
        Assert.Single(_repository.All);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Save_rejects_a_blank_name(string name)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.SaveAsync(new Product { Name = name, Sku = "AB-100" }));

        Assert.Equal("Name is required.", ex.Message);
        Assert.Empty(_repository.All);
    }

    [Fact]
    public async Task Save_rejects_a_name_longer_than_the_limit()
    {
        var name = new string('x', ProductService.NameMaxLength + 1);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveAsync(new Product { Name = name, Sku = "AB-100" }));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public async Task Save_rejects_a_negative_quantity_or_reorder_level(int quantity, int reorderLevel)
    {
        var product = new Product { Name = "Bolt", Sku = "B-1", Quantity = quantity, ReorderLevel = reorderLevel };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveAsync(product));
    }

    [Fact]
    public async Task Save_trims_the_sku_and_stores_it_in_upper_case()
    {
        var saved = await _service.SaveAsync(new Product { Name = "Bolt", Sku = "  ab-100 " });

        Assert.Equal("AB-100", saved.Sku);
    }

    [Fact]
    public async Task Save_rejects_a_blank_sku()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveAsync(new Product { Name = "Bolt", Sku = "  " }));

        Assert.Equal("SKU is required.", ex.Message);
    }

    [Fact]
    public async Task Save_rejects_a_duplicate_sku_whatever_the_case()
    {
        await _service.SaveAsync(new Product { Name = "Bolt", Sku = "ab-100" });

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.SaveAsync(new Product { Name = "Nut", Sku = "AB-100" }));

        Assert.Equal("SKU AB-100 is already used.", ex.Message);
        Assert.Single(_repository.All);
    }

    [Fact]
    public async Task Editing_a_product_may_keep_its_own_sku()
    {
        var bolt = _repository.Seed("Bolt", "AB-100");

        bolt.Name = "Hex bolt";
        var saved = await _service.SaveAsync(bolt);

        Assert.Equal("Hex bolt", saved.Name);
    }

    [Fact]
    public async Task Editing_never_changes_the_quantity()
    {
        var bolt = _repository.Seed("Bolt", "AB-100", quantity: 10);

        bolt.Quantity = 999;   // only stock movements may change it
        await _service.SaveAsync(bolt);

        Assert.Equal(10, _repository.All.Single().Quantity);
    }

    [Theory]
    [InlineData(5, 5, true)]
    [InlineData(4, 5, true)]
    [InlineData(6, 5, false)]
    public void Low_stock_means_quantity_at_or_below_the_reorder_level(int quantity, int reorderLevel, bool expected)
        => Assert.Equal(expected, new Product { Quantity = quantity, ReorderLevel = reorderLevel }.IsLowStock);
}
