using System.Windows;

namespace InventoryDesk.App.Services;

/// <summary>The real dialogs: WPF message boxes owned by the main window.</summary>
public sealed class DialogService : IDialogService
{
    public bool Confirm(string message, string title)
    {
        var owner = Application.Current?.MainWindow;
        var answer = owner is null
            ? MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
            : MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return answer == MessageBoxResult.Yes;
    }
}
