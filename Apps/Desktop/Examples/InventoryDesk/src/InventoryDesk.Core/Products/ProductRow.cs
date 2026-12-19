namespace InventoryDesk.Core.Products;

/// <summary>
/// One row of the product list: only the columns the grid shows. A read model (CQRS-lite): lists read these through
/// <see cref="IProductQueries"/>, with one lean query; changes go through <see cref="IProductService"/>, where the rules are.
/// </summary>
public sealed record ProductRow(int Id, string Sku, string Name, int OnHand, int ReorderLevel)
{
    /// <summary>The same rule as <see cref="Product.IsLowStock"/>.</summary>
    public bool IsLowStock => Product.IsLow(OnHand, ReorderLevel);
}
