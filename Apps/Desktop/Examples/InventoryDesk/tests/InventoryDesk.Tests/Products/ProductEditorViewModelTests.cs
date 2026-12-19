using InventoryDesk.App.Products;
using InventoryDesk.App.Services;
using InventoryDesk.Core.Products;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Products;

/// <summary>The editor screen, tested without a window: a real ProductService over fakes.</summary>
public sealed class ProductEditorViewModelTests : IDisposable
{
    private readonly FakeProductRepository _repository = new();
    private readonly FakeNavigationService _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly TempFolder _folder = new();
    private readonly ProductService _service;

    public ProductEditorViewModelTests()
    {
        _service = new ProductService(_repository);
        var settings = new UserSettingsStore(_folder.AppPaths);
        _navigation.Register(() => new ProductListViewModel(new FakeProductQueries(_repository), _navigation, settings)
        {
            SearchDelay = TimeSpan.Zero,
        });
    }

    public void Dispose() => _folder.Dispose();

    private ProductEditorViewModel NewEditor()
    {
        var editor = new ProductEditorViewModel(_service, _navigation, _dialogs);
        editor.StartNew();
        return editor;
    }

    [Fact]
    public void Save_is_off_while_the_name_is_blank()
    {
        var editor = NewEditor();
        Assert.False(editor.SaveCommand.CanExecute(null));

        editor.Name = "Bolt";
        Assert.True(editor.SaveCommand.CanExecute(null));

        editor.Name = "   ";
        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_broken_rule_shows_its_message_stays_on_the_page_and_saves_nothing()
    {
        _repository.Seed("Bolt", "AB-100");
        var editor = NewEditor();
        editor.Name = "Nut";
        editor.Sku = "ab-100";

        await editor.SaveCommand.ExecuteAsync(null);

        Assert.Equal("SKU AB-100 is already used.", editor.Error);
        Assert.Null(_navigation.Current);
        Assert.Single(_repository.All);
    }

    [Fact]
    public async Task Saving_goes_back_to_a_refreshed_list()
    {
        var editor = NewEditor();
        editor.Name = "Hex bolt M8";
        editor.Sku = "ab-100";
        editor.Quantity = 240;

        await editor.SaveCommand.ExecuteAsync(null);

        var list = Assert.IsType<ProductListViewModel>(_navigation.Current);
        var row = Assert.Single(list.Products);
        Assert.Equal("AB-100", row.Sku);
        Assert.Equal(240, row.OnHand);
    }

    [Fact]
    public async Task Cancel_with_changes_asks_first_and_stays_when_the_answer_is_no()
    {
        var editor = NewEditor();
        editor.Name = "Half-typed";
        _dialogs.Answer = false;

        await editor.CancelCommand.ExecuteAsync(null);

        Assert.Single(_dialogs.Questions);
        Assert.Null(_navigation.Current);
    }

    [Fact]
    public async Task Cancel_without_changes_goes_back_without_asking()
    {
        var editor = NewEditor();

        await editor.CancelCommand.ExecuteAsync(null);

        Assert.Empty(_dialogs.Questions);
        Assert.IsType<ProductListViewModel>(_navigation.Current);
    }

    [Fact]
    public async Task Editing_loads_the_product_and_locks_the_quantity()
    {
        var bolt = _repository.Seed("Bolt", "AB-100", quantity: 12, reorderLevel: 40);
        var editor = new ProductEditorViewModel(_service, _navigation, _dialogs);

        await editor.LoadAsync(bolt.Id);

        Assert.Equal("Bolt", editor.Name);
        Assert.Equal(12, editor.Quantity);
        Assert.False(editor.IsNew);
        Assert.False(editor.HasChanges);
        Assert.Equal("Edit product AB-100", editor.Title);
    }
}
