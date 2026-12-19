using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryDesk.App.Navigation;
using InventoryDesk.App.Products;
using InventoryDesk.Core.Common;
using InventoryDesk.Core.Products;
using InventoryDesk.Core.Stock;

namespace InventoryDesk.App.Stock;

/// <summary>
/// The receive/issue screen's controller for one product: the amount, an optional note, the two actions and the history.
/// The rule "you cannot issue more than is on hand" lives in StockService; this class only shows its message.
/// </summary>
public partial class StockMovementViewModel(
    IStockService stock,
    IProductService products,
    INavigationService navigation) : ObservableObject
{
    public ObservableCollection<StockMovement> History { get; } = [];

    [ObservableProperty]
    private int _productId;

    [ObservableProperty]
    private string _productName = "";

    [ObservableProperty]
    private string _sku = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLowStock))]
    private int _onHand;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLowStock))]
    private int _reorderLevel;

    [ObservableProperty]
    private int _amount = 1;

    [ObservableProperty]
    private string _note = "";

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    private string? _message;

    public bool IsLowStock => Product.IsLow(OnHand, ReorderLevel);

    public async Task LoadAsync(int productId)
    {
        var product = await products.FindAsync(productId);
        if (product is null)
        {
            Error = "This product no longer exists. Go back and reload the list.";
            return;
        }

        ProductId = product.Id;
        ProductName = product.Name;
        Sku = product.Sku;
        OnHand = product.Quantity;
        ReorderLevel = product.ReorderLevel;
        await RefreshHistoryAsync();
    }

    [RelayCommand]
    private Task ReceiveAsync() => MoveAsync(() => stock.ReceiveAsync(ProductId, Amount, Note), "Received");

    [RelayCommand]
    private Task IssueAsync() => MoveAsync(() => stock.IssueAsync(ProductId, Amount, Note), "Issued");

    [RelayCommand]
    private Task BackAsync() => navigation.NavigateTo<ProductListViewModel>().LoadCommand.ExecuteAsync(null);

    private async Task MoveAsync(Func<Task<int>> move, string verb)
    {
        Error = null;
        Message = null;
        try
        {
            OnHand = await move();
        }
        catch (BusinessRuleException ex)
        {
            Error = ex.Message;
            return;
        }

        Message = $"{verb} {Amount}. On hand: {OnHand}.";
        Note = "";
        await RefreshHistoryAsync();
    }

    private async Task RefreshHistoryAsync()
    {
        var movements = await stock.HistoryAsync(ProductId);
        History.Clear();
        foreach (var movement in movements)
            History.Add(movement);
    }
}
