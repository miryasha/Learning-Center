using InventoryDesk.Core.Products;
using InventoryDesk.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace InventoryDesk.Tests.Data;

/// <summary>Real writes against SQLite: the things a fake repository cannot prove. The list queries are in ProductQueriesTests.</summary>
public sealed class ProductRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();
    private readonly ProductRepository _repository;

    public ProductRepositoryTests() => _repository = new ProductRepository(_database.Factory);

    public void Dispose() => _database.Dispose();

    private Task<Product> AddAsync(string name, string sku, int quantity = 0, int reorderLevel = 0)
        => _repository.AddAsync(new Product { Name = name, Sku = sku, Quantity = quantity, ReorderLevel = reorderLevel });

    [Fact]
    public async Task The_database_itself_refuses_a_duplicate_sku()
    {
        await AddAsync("Bolt", "AB-100");

        // Straight to the repository, skipping the service's friendly check: the unique index is the guarantee.
        await Assert.ThrowsAsync<DbUpdateException>(() => AddAsync("Nut", "AB-100"));
    }

    [Fact]
    public async Task Updating_details_never_changes_the_quantity()
    {
        var bolt = await AddAsync("Bolt", "AB-100", quantity: 10);

        var changed = await _repository.UpdateDetailsAsync(new Product
        {
            Id = bolt.Id,
            Name = "Hex bolt",
            Sku = "AB-101",
            Quantity = 999,
            ReorderLevel = 3,
        });

        Assert.True(changed);
        var stored = await _repository.FindAsync(bolt.Id);
        Assert.Equal(("Hex bolt", "AB-101", 10, 3), (stored!.Name, stored.Sku, stored.Quantity, stored.ReorderLevel));
    }

    [Fact]
    public async Task Updating_a_product_that_is_gone_reports_false()
        => Assert.False(await _repository.UpdateDetailsAsync(new Product { Id = 404, Name = "Gone", Sku = "GONE" }));
}
