using InventoryDesk.App.Products;
using InventoryDesk.App.Services;
using InventoryDesk.Core.Products;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Products;

/// <summary>The import screen without a window: a fake file dialog, the real import over a fake repository.</summary>
public sealed class ProductImportViewModelTests : IDisposable
{
    private readonly FakeProductRepository _repository = new();
    private readonly FakeFileDialogService _files = new();
    private readonly FakeNavigationService _navigation = new();
    private readonly TempFolder _folder = new();

    public ProductImportViewModelTests()
    {
        var settings = new UserSettingsStore(_folder.AppPaths);
        _navigation.Register(() => new ProductListViewModel(new FakeProductQueries(_repository), _navigation, settings)
        {
            SearchDelay = TimeSpan.Zero,
        });
    }

    public void Dispose() => _folder.Dispose();

    private ProductImportViewModel NewScreen(IProductImportService? import = null)
        => new(import ?? new ProductImportService(new ProductService(_repository)), _files, _navigation);

    [Fact]
    public void Import_is_off_until_a_file_is_chosen_with_Browse()
    {
        var screen = NewScreen();
        Assert.False(screen.ImportCommand.CanExecute(null));

        _files.FileToPick = @"C:\Imports\products.csv";
        screen.BrowseCommand.Execute(null);

        Assert.Equal(ProductImportViewModel.CsvFilter, _files.AskedFilter);
        Assert.Equal(@"C:\Imports\products.csv", screen.FilePath);
        Assert.True(screen.ImportCommand.CanExecute(null));
    }

    [Fact]
    public void Closing_the_file_dialog_keeps_the_path_already_there()
    {
        var screen = NewScreen();
        screen.FilePath = @"C:\Imports\products.csv";
        _files.FileToPick = null;   // the user pressed Cancel in the dialog

        screen.BrowseCommand.Execute(null);

        Assert.Equal(@"C:\Imports\products.csv", screen.FilePath);
    }

    [Fact]
    public async Task After_an_import_it_shows_the_count_and_the_rows_that_were_not_imported()
    {
        var screen = NewScreen();
        screen.FilePath = _folder.WriteLines("products.csv",
            "Sku,Name,Quantity,ReorderLevel",
            "CD-031,Cable tie,900,200",
            "XX-1,Bad number,many,1",
            "EF-007,Fuse 10 A,5,5");

        await screen.ImportCommand.ExecuteAsync(null);

        Assert.Equal("Imported 2 products. 1 row was not imported (see below).", screen.Status);
        var problem = Assert.Single(screen.Problems);
        Assert.Equal(3, problem.Line);
        Assert.Equal(2, _repository.All.Count);
    }

    [Fact]
    public async Task Cancel_stops_the_import_and_says_so()
    {
        var import = new WaitingImport();
        var screen = NewScreen(import);
        screen.FilePath = @"C:\Imports\products.csv";

        var running = screen.ImportCommand.ExecuteAsync(null);
        await import.Started.Task;
        Assert.True(screen.ImportCancelCommand.CanExecute(null));
        screen.ImportCancelCommand.Execute(null);
        await running;

        Assert.Equal("Import canceled. Products imported before you pressed Cancel are kept.", screen.Status);
    }

    [Fact]
    public async Task A_file_without_the_column_names_shows_the_rule()
    {
        var screen = NewScreen();
        screen.FilePath = _folder.WriteLines("products.csv", "CD-031,Cable tie,900,200");

        await screen.ImportCommand.ExecuteAsync(null);

        Assert.Equal("The first line must be the column names: Sku,Name,Quantity,ReorderLevel", screen.Status);
    }

    [Fact]
    public async Task A_file_that_cannot_be_read_is_reported()
    {
        var screen = NewScreen();
        screen.FilePath = _folder.File("missing.csv");

        await screen.ImportCommand.ExecuteAsync(null);

        Assert.StartsWith("Could not read the file: ", screen.Status, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Back_returns_to_a_refreshed_product_list()
    {
        _repository.Seed("Fuse 10 A", "EF-007");
        var screen = NewScreen();

        await screen.BackCommand.ExecuteAsync(null);

        var list = Assert.IsType<ProductListViewModel>(_navigation.Current);
        Assert.Single(list.Products);
    }

    /// <summary>An import that runs until it is canceled, so the test can press Cancel while it runs.</summary>
    private sealed class WaitingImport : IProductImportService
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<ImportResult> ImportAsync(string path, IProgress<int>? progress, CancellationToken ct = default)
        {
            Started.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
            return new ImportResult(0, []);
        }
    }
}
