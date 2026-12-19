using InventoryDesk.Core.Products;

namespace InventoryDesk.Tests.Fakes;

/// <summary>
/// Products kept in a list instead of a database. Hands out copies, like a real database would,
/// so a test cannot pass by accident because two objects are secretly the same instance.
/// </summary>
public sealed class FakeProductRepository : IProductRepository
{
    private readonly List<Product> _products = [];
    private int _nextId = 1;

    public IReadOnlyList<Product> All => _products.Select(Copy).ToList();

    /// <summary>Puts a product straight into storage, bypassing the rules. For arranging tests.</summary>
    public Product Seed(string name, string sku, int quantity = 0, int reorderLevel = 0)
    {
        var product = new Product { Id = _nextId++, Name = name, Sku = sku, Quantity = quantity, ReorderLevel = reorderLevel };
        _products.Add(product);
        return Copy(product);
    }

    /// <summary>The stored instance, for FakeStockRepository to change the quantity.</summary>
    internal Product? Stored(int id) => _products.FirstOrDefault(p => p.Id == id);

    public Task<Product?> FindAsync(int id, CancellationToken ct = default)
    {
        var stored = Stored(id);
        return Task.FromResult(stored is null ? null : Copy(stored));
    }

    public Task<bool> SkuExistsAsync(string sku, int exceptId, CancellationToken ct = default)
        => Task.FromResult(_products.Any(p => p.Sku == sku && p.Id != exceptId));

    public Task<Product> AddAsync(Product product, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        product.Id = _nextId++;
        _products.Add(Copy(product));
        return Task.FromResult(product);
    }

    public Task<bool> UpdateDetailsAsync(Product product, CancellationToken ct = default)
    {
        var stored = Stored(product.Id);
        if (stored is null)
            return Task.FromResult(false);

        stored.Name = product.Name;
        stored.Sku = product.Sku;
        stored.ReorderLevel = product.ReorderLevel;   // like the real one: quantity is not touched
        return Task.FromResult(true);
    }

    private static Product Copy(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Sku = p.Sku,
        Quantity = p.Quantity,
        ReorderLevel = p.ReorderLevel,
    };
}
