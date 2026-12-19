using InventoryDesk.Core.Products;
using InventoryDesk.Data.Repositories;

namespace InventoryDesk.Tests.Data;

/// <summary>The list's read side (CQRS-lite) against real SQLite: search, the low-stock filter and the row shape.</summary>
public sealed class ProductQueriesTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();
    private readonly ProductRepository _repository;
    private readonly ProductQueries _queries;

    public ProductQueriesTests()
    {
        _repository = new ProductRepository(_database.Factory);
        _queries = new ProductQueries(_database.Factory);
    }

    public void Dispose() => _database.Dispose();

    private Task<Product> AddAsync(string name, string sku, int quantity = 0, int reorderLevel = 0)
        => _repository.AddAsync(new Product { Name = name, Sku = sku, Quantity = quantity, ReorderLevel = reorderLevel });

    [Fact]
    public async Task Search_matches_name_or_sku_in_any_case()
    {
        await AddAsync("Hex bolt M8", "AB-100");
        await AddAsync("Washer 8 mm", "AB-220");

        Assert.Equal("AB-100", Assert.Single(await _queries.ListAsync("BOLT", lowStockOnly: false)).Sku);
        Assert.Equal("AB-220", Assert.Single(await _queries.ListAsync("ab-22", lowStockOnly: false)).Sku);
    }

    [Fact]
    public async Task Search_treats_percent_and_underscore_as_plain_characters()
    {
        await AddAsync("Discount 10% pack", "DP-10");
        await AddAsync("Plain pack", "PP-01");

        Assert.Equal("DP-10", Assert.Single(await _queries.ListAsync("10%", lowStockOnly: false)).Sku);
        Assert.Empty(await _queries.ListAsync("_", lowStockOnly: false));
    }

    [Fact]
    public async Task Low_stock_filter_compares_quantity_with_reorder_level_in_sql()
    {
        await AddAsync("Bolt", "AB-100", quantity: 240, reorderLevel: 50);
        await AddAsync("Fuse", "EF-007", quantity: 5, reorderLevel: 5);

        Assert.Equal("EF-007", Assert.Single(await _queries.ListAsync(null, lowStockOnly: true)).Sku);
    }

    [Fact]
    public async Task Rows_come_back_sorted_by_name_with_the_columns_the_grid_shows()
    {
        await AddAsync("Washer 8 mm", "AB-220", quantity: 12, reorderLevel: 40);
        var bolt = await AddAsync("Hex bolt M8", "AB-100", quantity: 240, reorderLevel: 50);

        var rows = await _queries.ListAsync("  ", lowStockOnly: false);   // blank search means "everything"

        Assert.Equal(["Hex bolt M8", "Washer 8 mm"], rows.Select(r => r.Name));
        Assert.Equal(new ProductRow(bolt.Id, "AB-100", "Hex bolt M8", 240, 50), rows[0]);
        Assert.True(rows[1].IsLowStock);
    }

    [Fact]
    public async Task A_canceled_search_stops_with_OperationCanceledException()
    {
        await AddAsync("Bolt", "AB-100");
        using var canceled = new CancellationTokenSource();
        await canceled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _queries.ListAsync(null, lowStockOnly: false, canceled.Token));
    }
}
