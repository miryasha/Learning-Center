using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryDesk.App.Navigation;
using InventoryDesk.App.Services;
using InventoryDesk.Core.Common;
using InventoryDesk.Core.Products;

namespace InventoryDesk.App.Products;

/// <summary>
/// The product editor's controller: the fields, fast feedback (Save is off while the name is blank), and Save/Cancel.
/// The rules themselves live in ProductService; a broken rule comes back as a message shown in <see cref="Error"/>.
/// </summary>
public partial class ProductEditorViewModel(
    IProductService products,
    INavigationService navigation,
    IDialogService dialogs) : ObservableObject
{
    private Product _original = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNew))]
    [NotifyPropertyChangedFor(nameof(Title))]
    private int _id;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _name = "";

    [ObservableProperty]
    private string _sku = "";

    [ObservableProperty]
    private int _quantity;

    [ObservableProperty]
    private int _reorderLevel;

    /// <summary>The broken rule's message, or null. Shown in red under the fields.</summary>
    [ObservableProperty]
    private string? _error;

    /// <summary>Quantity can be typed only for a new product; after that it changes through stock movements.</summary>
    public bool IsNew => Id == 0;

    public string Title => IsNew ? "New product" : $"Edit product {_original.Sku}";

    public bool HasChanges =>
        Name != _original.Name || Sku != _original.Sku || Quantity != _original.Quantity || ReorderLevel != _original.ReorderLevel;

    public void StartNew() => Show(new Product());

    public async Task LoadAsync(int id)
    {
        var product = await products.FindAsync(id);
        if (product is null)
        {
            Error = "This product no longer exists. Go back and reload the list.";
            return;
        }

        Show(product);
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        Error = null;
        try
        {
            await products.SaveAsync(new Product
            {
                Id = Id,
                Name = Name,
                Sku = Sku,
                Quantity = Quantity,
                ReorderLevel = ReorderLevel,
            });
        }
        catch (BusinessRuleException ex)
        {
            Error = ex.Message;   // a broken rule: show it and stay here; nothing was saved
            return;
        }

        await BackToListAsync();
    }

    private bool CanSave() => !string.IsNullOrWhiteSpace(Name);

    [RelayCommand]
    private async Task CancelAsync()
    {
        if (HasChanges && !dialogs.Confirm("Discard your changes to this product?", "InventoryDesk"))
            return;

        await BackToListAsync();
    }

    private Task BackToListAsync() => navigation.NavigateTo<ProductListViewModel>().LoadCommand.ExecuteAsync(null);

    private void Show(Product product)
    {
        _original = product;
        Id = product.Id;
        Name = product.Name;
        Sku = product.Sku;
        Quantity = product.Quantity;
        ReorderLevel = product.ReorderLevel;
        Error = null;
        OnPropertyChanged(nameof(Title));
    }
}
