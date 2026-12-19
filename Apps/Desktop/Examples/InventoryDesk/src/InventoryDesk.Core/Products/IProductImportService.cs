namespace InventoryDesk.Core.Products;

/// <summary>Adds products from a CSV file. Every row goes through the product rules, like a product typed on screen.</summary>
public interface IProductImportService
{
    /// <summary>
    /// Imports the file at <paramref name="path"/>: a header line (<see cref="ProductLine.Header"/>), then one product per
    /// line. A line that cannot be read or breaks a rule is skipped and listed in <see cref="ImportResult.Problems"/>;
    /// the others are saved, one at a time. Reports progress from 0 to 100.
    /// Throws <see cref="Common.BusinessRuleException"/> when the header is missing, an <see cref="IOException"/> when the
    /// file cannot be read, and <see cref="OperationCanceledException"/> when canceled: the rows saved before the cancel stay.
    /// </summary>
    Task<ImportResult> ImportAsync(string path, IProgress<int>? progress, CancellationToken ct = default);
}
