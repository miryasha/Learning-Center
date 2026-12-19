using System.Windows;
using TimeLog.ViewModels;

namespace TimeLog.Views;

/// <summary>The one window. Code-behind only connects the View to its ViewModel; no logic lives here.</summary>
public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
