namespace InventoryDesk.Core.Products;

/// <summary>A product the business keeps in stock. Plain C#: the database mapping lives in the Data project.</summary>
public sealed class Product
{
    public int Id { get; set; }

    /// <summary>Required, at most <see cref="ProductService.NameMaxLength"/> characters.</summary>
    public string Name { get; set; } = "";

    /// <summary>Stock-keeping unit: required, unique, stored trimmed and in upper case.</summary>
    public string Sku { get; set; } = "";

    /// <summary>On hand. Never negative. After creation it changes only through stock movements.</summary>
    public int Quantity { get; set; }

    /// <summary>At or below this quantity the product is low on stock. Never negative.</summary>
    public int ReorderLevel { get; set; }

    /// <summary>Not stored: EF Core ignores get-only properties. Queries use the two columns instead.</summary>
    public bool IsLowStock => IsLow(Quantity, ReorderLevel);

    /// <summary>The low-stock rule, in one place: on hand at or below the reorder level. Used by every screen that shows it.</summary>
    public static bool IsLow(int quantity, int reorderLevel) => quantity <= reorderLevel;
}
