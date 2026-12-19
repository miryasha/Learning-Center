using System.Data.Common;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryDesk.App.Backups;
using InventoryDesk.App.Navigation;
using InventoryDesk.Core.Backups;

namespace InventoryDesk.App.Shell;

/// <summary>
/// The main window's controller: the page currently shown, the status line, and the header's two backup actions:
/// Back up now, and Restore from backup.
/// </summary>
public partial class ShellViewModel(IBackupService backups, INavigationService navigation) : ObservableObject
{
    /// <summary>The ViewModel of the page on screen. The navigation service sets it.</summary>
    [ObservableProperty]
    private object? _currentPage;

    [ObservableProperty]
    private string _status = "Ready";

    public string Title { get; } = $"InventoryDesk {AppVersion.Current}";

    [RelayCommand]
    private async Task BackUpNowAsync()
    {
        Status = "Backing up...";
        try
        {
            var file = await backups.BackUpNowAsync(BackupReasons.Manual);
            Status = file is null ? "There is nothing to back up yet." : $"Backed up to {file}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbException)
        {
            // An expected failure (disk full, folder locked): say so. Anything else is a bug and reaches the crash handler.
            Status = $"Backup failed: {ex.Message}";
        }
    }

    /// <summary>Run once at start-up: a backup when the newest is more than a day old. Quiet when none was due.</summary>
    [RelayCommand]
    private async Task BackUpIfDueAsync()
    {
        try
        {
            var file = await backups.BackUpIfDueAsync();
            if (file is not null)
                Status = $"Daily backup saved to {file}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbException)
        {
            Status = $"The daily backup failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private Task RestoreAsync() => navigation.NavigateTo<RestoreViewModel>().LoadCommand.ExecuteAsync(null);
}
