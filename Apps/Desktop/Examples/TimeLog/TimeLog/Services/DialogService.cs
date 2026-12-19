using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace TimeLog.Services;

/// <summary>
/// The real dialogs: WPF message boxes and the Windows Save As dialog, owned by the main window. One class implements
/// both small interfaces; App.xaml.cs registers it once and hands it out under each, so each ViewModel asks only for
/// what it uses.
/// </summary>
public sealed class DialogService : IDialogService, IFileDialogService
{
    public bool Confirm(string message, string title)
    {
        var owner = Application.Current?.MainWindow;
        var answer = owner is null
            ? MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
            : MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return answer == MessageBoxResult.Yes;
    }

    public string? AskSaveFile(string defaultName)
    {
        var extension = Path.GetExtension(defaultName);
        var dialog = new SaveFileDialog
        {
            FileName = defaultName,
            DefaultExt = extension,
            Filter = extension.ToUpperInvariant() switch
            {
                ".CSV" => "CSV file (*.csv)|*.csv",
                ".JSON" => "JSON file (*.json)|*.json",
                ".DB" => "TimeLog backup (*.db)|*.db",
                _ => "All files (*.*)|*.*",
            },
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            OverwritePrompt = true,
        };
        return dialog.ShowDialog(Application.Current?.MainWindow) == true ? dialog.FileName : null;
    }
}
