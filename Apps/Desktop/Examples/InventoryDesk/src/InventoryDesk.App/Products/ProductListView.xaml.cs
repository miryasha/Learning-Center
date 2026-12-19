using System.Windows.Controls;

namespace InventoryDesk.App.Products;

/// <summary>Draws a ProductListViewModel. No logic here: everything is a binding to the ViewModel.</summary>
public partial class ProductListView : UserControl
{
    public ProductListView() => InitializeComponent();
}
