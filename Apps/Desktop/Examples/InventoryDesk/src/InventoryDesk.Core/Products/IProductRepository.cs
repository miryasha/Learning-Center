namespace InventoryDesk.Core.Products;

/// <summary>
/// How Core asks for stored products. Declared here because Core needs it; implemented in the Data project.
/// This is the dependency rule in one file: Data depends on Core, never the other way round.
/// Lists for screens are read through <see cref="IProductQueries"/> instead.
/// </summary>
public interface IProductRepository
{
    /// <summary>The product, or <c>null</c> when there is none with that id.</summary>
    Task<Product?> FindAsync(int id, CancellationToken ct = default);

    /// <summary>True when another product (not <paramref name="exceptId"/>) already uses the SKU.</summary>
    Task<bool> SkuExistsAsync(string sku, int exceptId, CancellationToken ct = default);

    /// <summary>Stores a new product and returns it with its new id.</summary>
    Task<Product> AddAsync(Product product, CancellationToken ct = default);

    /// <summary>
    /// Saves the name, SKU and reorder level. The quantity is not saved here: it changes only through stock movements.
    /// Returns false when the product no longer exists.
    /// </summary>
    Task<bool> UpdateDetailsAsync(Product product, CancellationToken ct = default);
}
