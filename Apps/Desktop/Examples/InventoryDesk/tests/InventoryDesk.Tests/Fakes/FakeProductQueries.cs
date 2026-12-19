using InventoryDesk.Core.Products;

namespace InventoryDesk.Tests.Fakes;

/// <summary>The list's reads, answered from a <see cref="FakeProductRepository"/>'s products. Counts the queries that ran.</summary>
public sealed class FakeProductQueries(FakeProductRepository products) : IProductQueries
{
    private int _queries;

    /// <summary>How many queries actually ran (a search canceled while it waited never gets here).</summary>
    public int Queries => _queries;

    public Task<IReadOnlyList<ProductRow>> ListAsync(string? search, bool lowStockOnly, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Interlocked.Increment(ref _queries);

        IEnumerable<Product> query = products.All;
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                                  || p.Sku.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (lowStockOnly)
            query = query.Where(p => p.IsLowStock);

        IReadOnlyList<ProductRow> rows = query
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .Select(p => new ProductRow(p.Id, p.Sku, p.Name, p.Quantity, p.ReorderLevel))
            .ToList();
        return Task.FromResult(rows);
    }
}
