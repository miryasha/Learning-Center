using System.Collections.ObjectModel;
using System.Data.Common;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryDesk.App.Navigation;
using InventoryDesk.App.Products;
using InventoryDesk.App.Services;
using InventoryDesk.Core.Backups;
using InventoryDesk.Core.Common;

namespace InventoryDesk.App.Backups;

/// <summary>
/// The restore screen's controller: the backups, newest first; the one the user picks; a clear question before anything
/// changes; and what happened afterwards. The restore itself (check, safety copy, copy, upgrade) is IBackupService's job.
/// </summary>
public partial class RestoreViewModel(
    IBackupService backups,
    IDialogService dialogs,
    INavigationService navigation) : ObservableObject
{
    public ObservableCollection<BackupFile> Backups { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RestoreCommand))]
    private BackupFile? _selected;

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    private string? _message;

    /// <summary>Where the backups are, so the user can find them (or copy them somewhere safe).</summary>
    public string BackupFolder => backups.BackupFolder;

    [RelayCommand]
    private async Task LoadAsync()
    {
        var list = await backups.ListAsync();
        Backups.Clear();
        foreach (var backup in list)
            Backups.Add(backup);
        Selected = null;

        if (list.Count == 0)
            Error = "There are no backups yet. Press Back up now to make one.";
    }

    [RelayCommand(CanExecute = nameof(CanRestore))]
    private async Task RestoreAsync()
    {
        var backup = Selected!;
        var when = backup.WrittenUtc.ToLocalTime();
        var question =
            $"Restore the backup from {when:g}?\n\n" +
            "Every product and all stock history will be replaced by what was in that backup.\n\n" +
            "Your data as it is now is backed up first (\"Before a restore\" in the list), so you can undo this " +
            "by restoring that copy.";
        if (!dialogs.Confirm(question, "Restore from backup"))
            return;

        Error = null;
        Message = null;
        try
        {
            var safetyCopy = await backups.RestoreAsync(backup.FilePath);
            Message = $"Restored the backup from {when:g}."
                      + (safetyCopy is null ? "" : $" Your data from just before is saved as {Path.GetFileName(safetyCopy)}.");
        }
        catch (BusinessRuleException ex)
        {
            Error = ex.Message;   // a damaged or foreign file: refused, nothing changed
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbException)
        {
            Error = $"The restore failed: {ex.Message}";
        }

        await LoadAsync();   // the list now also holds the before-restore copy
    }

    private bool CanRestore() => Selected is not null;

    [RelayCommand]
    private Task BackAsync() => navigation.NavigateTo<ProductListViewModel>().LoadCommand.ExecuteAsync(null);
}
