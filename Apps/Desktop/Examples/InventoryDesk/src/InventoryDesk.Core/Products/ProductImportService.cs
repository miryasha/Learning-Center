using InventoryDesk.Core.Common;

namespace InventoryDesk.Core.Products;

/// <summary>
/// The CSV import. It knows nothing about WPF: it takes an <see cref="IProgress{T}"/> and a token, both easy to fake in a
/// test. The rules stay in <see cref="IProductService"/>: an imported product is checked exactly like a typed one.
/// </summary>
public sealed class ProductImportService(IProductService products) : IProductImportService
{
    public async Task<ImportResult> ImportAsync(string path, IProgress<int>? progress, CancellationToken ct = default)
    {
        var lines = await File.ReadAllLinesAsync(path, ct);
        if (lines.Length == 0 || !ProductLine.IsHeader(lines[0]))
            throw new BusinessRuleException($"The first line must be the column names: {ProductLine.Header}");

        var imported = 0;
        var problems = new List<ImportProblem>();
        for (var i = 1; i < lines.Length; i++)
        {
            ct.ThrowIfCancellationRequested();   // stop between rows: every row before this one is saved
            if (!string.IsNullOrWhiteSpace(lines[i]))
            {
                try
                {
                    await products.SaveAsync(ProductLine.Parse(lines[i]), ct);
                    imported++;
                }
                catch (BusinessRuleException ex)
                {
                    problems.Add(new ImportProblem(Line: i + 1, ex.Message));   // skip this row, keep going
                }
            }

            progress?.Report(i * 100 / (lines.Length - 1));
        }

        return new ImportResult(imported, problems);
    }
}
