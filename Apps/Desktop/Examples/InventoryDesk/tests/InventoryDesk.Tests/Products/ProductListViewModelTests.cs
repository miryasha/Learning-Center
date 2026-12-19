using InventoryDesk.App.Products;
using InventoryDesk.App.Services;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Products;

public sealed class ProductListViewModelTests : IDisposable
{
    private readonly FakeProductRepository _repository = new();
    private readonly FakeProductQueries _queries;
    private readonly FakeNavigationService _navigation = new();
    private readonly TempFolder _folder = new();
    private readonly UserSettingsStore _settings;
    private readonly ProductListViewModel _list;

    public ProductListViewModelTests()
    {
        _repository.Seed("Hex bolt M8", "AB-100", quantity: 240, reorderLevel: 50);
        _repository.Seed("Washer 8 mm", "AB-220", quantity: 12, reorderLevel: 40);
        _repository.Seed("Cable tie 200 mm", "CD-031", quantity: 900, reorderLevel: 200);
        _queries = new FakeProductQueries(_repository);
        _settings = new UserSettingsStore(_folder.AppPaths);
        _list = NewList();
    }

    public void Dispose() => _folder.Dispose();

    private ProductListViewModel NewList()
        => new(_queries, _navigation, _settings) { SearchDelay = TimeSpan.Zero };

    [Fact]
    public async Task Load_shows_every_product_and_counts_the_low_ones()
    {
        await _list.LoadCommand.ExecuteAsync(null);

        Assert.Equal(3, _list.Products.Count);
        Assert.Equal("3 products, 1 low on stock", _list.Summary);
    }

    [Fact]
    public async Task Typing_a_search_filters_by_name_or_sku()
    {
        await _list.LoadCommand.ExecuteAsync(null);

        _list.SearchText = "bolt";
        Assert.Equal("AB-100", Assert.Single(_list.Products).Sku);

        _list.SearchText = "cd-0";
        Assert.Equal("CD-031", Assert.Single(_list.Products).Sku);
    }

    [Fact]
    public async Task Low_stock_only_keeps_the_products_at_or_below_their_reorder_level()
    {
        await _list.LoadCommand.ExecuteAsync(null);

        _list.LowStockOnly = true;

        Assert.Equal("AB-220", Assert.Single(_list.Products).Sku);
    }

    [Fact]
    public async Task Edit_and_stock_are_off_until_a_product_is_selected()
    {
        await _list.LoadCommand.ExecuteAsync(null);
        Assert.False(_list.EditCommand.CanExecute(null));
        Assert.False(_list.StockCommand.CanExecute(null));

        _list.Selected = _list.Products[0];

        Assert.True(_list.EditCommand.CanExecute(null));
        Assert.True(_list.StockCommand.CanExecute(null));
    }

    [Fact]
    public async Task Typing_quickly_runs_one_search_for_the_last_text_only()
    {
        var list = new ProductListViewModel(_queries, _navigation, _settings) { SearchDelay = TimeSpan.FromMilliseconds(200) };

        list.SearchText = "b";
        list.SearchText = "bo";
        list.SearchText = "bolt";   // each key press cancels the search still waiting before it
        await list.SearchCommand.ExecutionTask!;

        Assert.Equal(1, _queries.Queries);
        Assert.Equal("AB-100", Assert.Single(list.Products).Sku);
    }

    [Fact]
    public async Task The_low_stock_filter_is_remembered_for_next_time()
    {
        await _list.LoadCommand.ExecuteAsync(null);

        _list.LowStockOnly = true;
        var nextTime = NewList();

        Assert.True(nextTime.LowStockOnly);
        Assert.True(_settings.Load().LowStockOnly);
    }

    [Fact]
    public void Import_opens_the_import_screen()
    {
        _navigation.Register(() => new ProductImportViewModel(
            new Core.Products.ProductImportService(new Core.Products.ProductService(_repository)),
            new FakeFileDialogService(), _navigation));

        _list.ImportCommand.Execute(null);

        Assert.IsType<ProductImportViewModel>(_navigation.Current);
    }
}
