using System.Windows;

namespace InventoryDesk.App.Shell;

/// <summary>The one window. Code-behind only connects the View to its ViewModel; no logic lives here.</summary>
public partial class MainWindow : Window
{
    public MainWindow(ShellViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
