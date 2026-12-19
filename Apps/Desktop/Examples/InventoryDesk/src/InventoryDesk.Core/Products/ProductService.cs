using InventoryDesk.Core.Common;

namespace InventoryDesk.Core.Products;

/// <summary>The product rules, in one place. Screens and the CSV import call this; it calls the repository.</summary>
public sealed class ProductService(IProductRepository products) : IProductService
{
    public const int NameMaxLength = 100;
    public const int SkuMaxLength = 32;

    public Task<Product?> FindAsync(int id, CancellationToken ct = default) => products.FindAsync(id, ct);

    public async Task<Product> SaveAsync(Product product, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        product.Name = product.Name.Trim();
        if (product.Name.Length == 0)
            throw new BusinessRuleException("Name is required.");
        if (product.Name.Length > NameMaxLength)
            throw new BusinessRuleException($"Name can be at most {NameMaxLength} characters.");

        if (product.Quantity < 0 || product.ReorderLevel < 0)
            throw new BusinessRuleException("Quantity and reorder level cannot be negative.");

        product.Sku = product.Sku.Trim().ToUpperInvariant();
        if (product.Sku.Length == 0)
            throw new BusinessRuleException("SKU is required.");
        if (product.Sku.Length > SkuMaxLength)
            throw new BusinessRuleException($"SKU can be at most {SkuMaxLength} characters.");
        if (await products.SkuExistsAsync(product.Sku, exceptId: product.Id, ct))
            throw new BusinessRuleException($"SKU {product.Sku} is already used.");

        if (product.Id == 0)
            return await products.AddAsync(product, ct);

        if (!await products.UpdateDetailsAsync(product, ct))
            throw new BusinessRuleException("This product no longer exists. Reload the list.");
        return product;
    }
}
