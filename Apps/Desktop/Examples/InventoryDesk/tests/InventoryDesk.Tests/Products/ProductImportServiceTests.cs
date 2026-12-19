using InventoryDesk.Core.Common;
using InventoryDesk.Core.Products;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Products;

/// <summary>The CSV import: real ProductService rules over a fake repository, real files in a temporary folder.</summary>
public sealed class ProductImportServiceTests : IDisposable
{
    private readonly FakeProductRepository _repository = new();
    private readonly TempFolder _folder = new();
    private readonly ProductImportService _import;

    public ProductImportServiceTests() => _import = new ProductImportService(new ProductService(_repository));

    public void Dispose() => _folder.Dispose();

    /// <summary>Records every report as it happens (Progress&lt;T&gt; would post them to another thread later).</summary>
    private sealed class RecordingProgress(Action<int>? onReport = null) : IProgress<int>
    {
        public List<int> Reports { get; } = [];

        public void Report(int value)
        {
            Reports.Add(value);
            onReport?.Invoke(value);
        }
    }

    [Fact]
    public async Task Every_valid_row_is_saved_and_progress_reaches_100()
    {
        var file = _folder.WriteLines("products.csv",
            "Sku,Name,Quantity,ReorderLevel",
            "ab-100,Hex bolt M8,240,50",
            "CD-031,\"Cable tie, 200 mm\",900,200",
            "",
            "EF-007,Fuse 10 A,5,5");
        var progress = new RecordingProgress();

        var result = await _import.ImportAsync(file, progress);

        Assert.Equal(3, result.Imported);
        Assert.Empty(result.Problems);
        Assert.Equal(["AB-100", "CD-031", "EF-007"], _repository.All.Select(p => p.Sku).Order(StringComparer.Ordinal));
        Assert.Equal("Cable tie, 200 mm", _repository.All.Single(p => p.Sku == "CD-031").Name);   // the quoted comma
        Assert.Equal([25, 50, 75, 100], progress.Reports);
    }

    [Fact]
    public async Task Bad_rows_are_listed_by_line_number_and_the_good_ones_still_import()
    {
        _repository.Seed("Hex bolt M8", "AB-100");
        var file = _folder.WriteLines("products.csv",
            "Sku,Name,Quantity,ReorderLevel",
            "CD-031,Cable tie,900,200",
            "AB-100,Duplicate bolt,1,1",
            "XX-1,Bad number,many,1",
            "XX-2,Too few values",
            "EF-007,Fuse 10 A,5,5");

        var result = await _import.ImportAsync(file, progress: null);

        Assert.Equal(2, result.Imported);
        Assert.Equal(
            [
                new ImportProblem(3, "SKU AB-100 is already used."),
                new ImportProblem(4, "Quantity \"many\" is not a whole number."),
                new ImportProblem(5, "Expected 4 values (Sku,Name,Quantity,ReorderLevel) but found 2."),
            ],
            result.Problems);
        Assert.Equal(3, _repository.All.Count);
    }

    [Fact]
    public async Task A_file_without_the_column_names_is_refused_before_anything_is_saved()
    {
        var file = _folder.WriteLines("products.csv", "AB-100,Hex bolt M8,240,50");

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _import.ImportAsync(file, progress: null));

        Assert.Equal("The first line must be the column names: Sku,Name,Quantity,ReorderLevel", refused.Message);
        Assert.Empty(_repository.All);
    }

    [Fact]
    public async Task Cancel_stops_between_rows_and_keeps_the_rows_already_saved()
    {
        var file = _folder.WriteLines("products.csv",
            "Sku,Name,Quantity,ReorderLevel",
            "AB-100,Hex bolt M8,240,50",
            "CD-031,Cable tie,900,200",
            "EF-007,Fuse 10 A,5,5");
        using var cancel = new CancellationTokenSource();
        var progress = new RecordingProgress(_ => cancel.Cancel());   // the user presses Cancel after the first row

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _import.ImportAsync(file, progress, cancel.Token));

        Assert.Equal("AB-100", Assert.Single(_repository.All).Sku);
    }

    [Fact]
    public async Task The_sample_file_in_the_user_guide_imports_as_the_README_says()
    {
        // The walkthrough has already added these two by hand when it imports the file.
        _repository.Seed("Hex bolt M8", "AB-100", quantity: 240, reorderLevel: 50);
        _repository.Seed("Washer 8 mm", "AB-220", quantity: 112, reorderLevel: 40);
        var sample = Path.Combine(ArchitectureTests.RepositoryRoot(), "docs", "guide", "sample-products.csv");

        var result = await _import.ImportAsync(sample, progress: null);

        Assert.Equal(3, result.Imported);
        Assert.Equal(
            [
                new ImportProblem(4, "Quantity \"many\" is not a whole number."),
                new ImportProblem(6, "SKU AB-100 is already used."),
            ],
            result.Problems);
        Assert.Equal(5, _repository.All.Count);
        Assert.Equal("EF-007", Assert.Single(_repository.All, p => p.IsLowStock).Sku);   // "5 products, 1 low on stock"
    }

    [Fact]
    public async Task A_missing_file_is_an_IOException_for_the_screen_to_report()
        => await Assert.ThrowsAnyAsync<IOException>(() => _import.ImportAsync(_folder.File("missing.csv"), progress: null));
}
