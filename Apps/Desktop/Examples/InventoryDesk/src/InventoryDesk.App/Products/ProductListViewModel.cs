using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryDesk.App.Navigation;
using InventoryDesk.App.Services;
using InventoryDesk.App.Stock;
using InventoryDesk.Core.Products;

namespace InventoryDesk.App.Products;

/// <summary>
/// The product list's controller: the search, the filter, the rows and the selected product.
/// It reads lean rows through IProductQueries (Core); it never touches the database or a View.
/// </summary>
public partial class ProductListViewModel(
    IProductQueries queries,
    INavigationService navigation,
    UserSettingsStore settings) : ObservableObject
{
    /// <summary>The query running now. Starting a new one cancels it, so an old, slow answer never replaces a newer one.</summary>
    private CancellationTokenSource? _query;

    public ObservableCollection<ProductRow> Products { get; } = [];

    /// <summary>
    /// How long the search waits after the last key press before it asks the database: typing "washer" (or a barcode
    /// scanner sending it) is one search, not six. Tests set it to zero.
    /// </summary>
    public TimeSpan SearchDelay { get; set; } = TimeSpan.FromMilliseconds(250);

    [ObservableProperty]
    private string _searchText = "";

    /// <summary>Remembered for next time in usersettings.json.</summary>
    [ObservableProperty]
    private bool _lowStockOnly = settings.Load().LowStockOnly;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand))]
    [NotifyCanExecuteChangedFor(nameof(StockCommand))]
    private ProductRow? _selected;

    [ObservableProperty]
    private string _summary = "";

    /// <summary>Loads now. AllowConcurrentExecutions: a load may start while another still runs; it cancels that one.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task LoadAsync() => QueryAsync(TimeSpan.Zero);

    /// <summary>Search as you type: waits for a pause in the typing, then loads. Each key press cancels the search before it.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SearchAsync() => QueryAsync(SearchDelay);

    // The toolkit calls these when the property changes.
    partial void OnSearchTextChanged(string value) => SearchCommand.Execute(null);

    partial void OnLowStockOnlyChanged(bool value)
    {
        settings.Save(settings.Load() with { LowStockOnly = value });
        LoadCommand.Execute(null);
    }

    [RelayCommand]
    private void New() => navigation.NavigateTo<ProductEditorViewModel>().StartNew();

    [RelayCommand]
    private void Import() => navigation.NavigateTo<ProductImportViewModel>();

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task EditAsync() => navigation.NavigateTo<ProductEditorViewModel>().LoadAsync(Selected!.Id);

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task StockAsync() => navigation.NavigateTo<StockMovementViewModel>().LoadAsync(Selected!.Id);

    private bool HasSelection() => Selected is not null;

    private async Task QueryAsync(TimeSpan delay)
    {
        using var query = new CancellationTokenSource();
        var previous = _query;
        _query = query;
        previous?.Cancel();   // the query before this one is no longer wanted
        try
        {
            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, query.Token);   // another key press within the delay cancels this wait

            var rows = await queries.ListAsync(SearchText, LowStockOnly, query.Token);
            query.Token.ThrowIfCancellationRequested();   // finished, but a newer query has started: drop this answer
            Show(rows);
        }
        catch (OperationCanceledException) when (query.IsCancellationRequested)
        {
            // Replaced by a newer query. Nothing to do: that one shows its own rows.
        }
        finally
        {
            if (_query == query)
                _query = null;
        }
    }

    private void Show(IReadOnlyList<ProductRow> rows)
    {
        var selectedId = Selected?.Id;
        Products.Clear();
        foreach (var row in rows)
            Products.Add(row);

        Selected = Products.FirstOrDefault(p => p.Id == selectedId);
        var low = rows.Count(p => p.IsLowStock);
        Summary = $"{rows.Count} product{(rows.Count == 1 ? "" : "s")}, {low} low on stock";
    }
}
