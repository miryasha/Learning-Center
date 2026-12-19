namespace InventoryDesk.Core.Products;

/// <summary>
/// Lean reads for lists (CQRS-lite): reads skip the entities and the rules and return exactly what a screen shows.
/// Writes still go through <see cref="IProductService"/>. Declared here; implemented in the Data project.
/// </summary>
public interface IProductQueries
{
    /// <summary>
    /// Products whose name or SKU contains <paramref name="search"/> (any case; blank means all), only those low on stock
    /// when <paramref name="lowStockOnly"/> is true, ordered by name.
    /// </summary>
    Task<IReadOnlyList<ProductRow>> ListAsync(string? search, bool lowStockOnly, CancellationToken ct = default);
}
