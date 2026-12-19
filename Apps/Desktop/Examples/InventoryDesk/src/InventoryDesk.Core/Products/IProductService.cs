namespace InventoryDesk.Core.Products;

/// <summary>
/// What the screens may change about products. Every product rule is enforced behind this interface.
/// The product list reads through <see cref="IProductQueries"/>.
/// </summary>
public interface IProductService
{
    /// <summary>The product, or <c>null</c> when it does not exist.</summary>
    Task<Product?> FindAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// Creates the product when its <see cref="Product.Id"/> is 0, otherwise saves its details.
    /// Throws <see cref="Common.BusinessRuleException"/> when a rule is broken; nothing is saved then.
    /// </summary>
    Task<Product> SaveAsync(Product product, CancellationToken ct = default);
}
