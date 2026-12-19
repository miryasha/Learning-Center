using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeLog.Data;
using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.ViewModels;

/// <summary>
/// The shell's controller: which page is showing, the status line, the light or dark theme, and the menu commands
/// (File › Back up my data, Help › Open log folder, Help › Check for updates). It hosts the three pages: showing one
/// puts it in <see cref="CurrentPage"/>, and a DataTemplate in MainWindow.xaml picks the View that draws it.
/// </summary>
public sealed partial class MainViewModel(
    TimerViewModel timer,
    ReportViewModel report,
    ProjectsViewModel projects,
    UserSettingsStore settings,
    IThemeService themes,
    IBackupService backups,
    IFileDialogService files,
    IDialogService dialogs,
    IUpdateService updates,
    IFolderOpener folders,
    AppPaths paths,
    IClock clock) : ObservableObject
{
    public TimerViewModel Timer { get; } = timer;

    public ReportViewModel Report { get; } = report;

    public ProjectsViewModel Projects { get; } = projects;

    public string Title { get; } = $"TimeLog {AppVersion.Current}";

    /// <summary>The page ViewModel on screen.</summary>
    [ObservableProperty]
    private object? _currentPage;

    [ObservableProperty]
    private string _status = "Ready";

    /// <summary>The theme the user chose last time is read once, here; changing it applies and saves it.</summary>
    [ObservableProperty]
    private bool _isDarkTheme = settings.Load().Theme == UserSettings.DarkTheme;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallUpdateCommand))]
    private bool _isUpdateAvailable;

    [RelayCommand]
    private Task ShowTimerAsync()
    {
        CurrentPage = Timer;
        return Timer.LoadCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private Task ShowReportAsync()
    {
        CurrentPage = Report;
        return Report.LoadCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private Task ShowProjectsAsync()
    {
        CurrentPage = Projects;
        return Projects.LoadCommand.ExecuteAsync(null);
    }

    /// <summary>File › Back up my data: a compact copy of the database, to a file the user chooses (a USB stick, OneDrive).</summary>
    [RelayCommand]
    private async Task BackUpAsync()
    {
        var today = clock.UtcNow.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var file = files.AskSaveFile($"timelog-backup-{today}.db");
        if (file is null)
            return;   // the user canceled

        Status = "Backing up...";
        try
        {
            await backups.SaveCopyAsAsync(file);
            Status = $"Backed up to {file}";
        }
        catch (BusinessRuleException ex)
        {
            Status = ex.Message;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbException)
        {
            // An expected failure (disk full, no permission): say so. Anything else is a bug and reaches the crash handler.
            Status = $"Backup failed: {ex.Message}";
        }
    }

    /// <summary>Help › Open log folder: where support looks first.</summary>
    [RelayCommand]
    private void OpenLogFolder() => folders.Open(paths.LogsFolder);

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        Status = "Checking for updates...";
        var check = await updates.CheckAsync();
        IsUpdateAvailable = check.IsUpdateAvailable;
        Status = check.Message;
    }

    [RelayCommand(CanExecute = nameof(IsUpdateAvailable))]
    private async Task InstallUpdateAsync()
    {
        if (!dialogs.Confirm("TimeLog will close, install the new version and open again. Your data stays where it is.\n\nInstall now?",
                             "Install update"))
            return;

        Status = "Downloading the update...";
        try
        {
            await updates.DownloadAndRestartAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            Status = $"The update could not be downloaded: {ex.Message}";
        }
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        var theme = value ? UserSettings.DarkTheme : UserSettings.LightTheme;
        themes.Apply(theme);
        if (!settings.Save(settings.Load() with { Theme = theme }))
            Status = "Your theme could not be saved for next time. The details are in the log.";
    }
}
