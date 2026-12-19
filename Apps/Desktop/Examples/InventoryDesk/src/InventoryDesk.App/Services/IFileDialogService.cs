namespace InventoryDesk.App.Services;

/// <summary>
/// The Windows open-file dialog, behind an interface: a ViewModel asks for a file without knowing about WPF, and a test
/// answers for the user (see FakeFileDialogService). Separate from IDialogService, so a screen asks only for what it uses.
/// </summary>
public interface IFileDialogService
{
    /// <summary>Lets the user pick an existing file. <paramref name="filter"/> is like "CSV files (*.csv)|*.csv". Null when canceled.</summary>
    string? AskOpenFile(string filter);
}
