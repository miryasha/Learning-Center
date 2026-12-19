using System.Windows;
using Microsoft.Win32;

namespace InventoryDesk.App.Services;

/// <summary>The real open-file dialog, owned by the main window.</summary>
public sealed class FileDialogService : IFileDialogService
{
    public string? AskOpenFile(string filter)
    {
        var dialog = new OpenFileDialog { Filter = filter, CheckFileExists = true };
        var owner = Application.Current?.MainWindow;
        var chosen = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        return chosen == true ? dialog.FileName : null;
    }
}
