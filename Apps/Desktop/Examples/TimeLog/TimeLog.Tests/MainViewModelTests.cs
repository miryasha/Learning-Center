using TimeLog.Models;
using TimeLog.Services;
using TimeLog.Tests.Fakes;
using TimeLog.ViewModels;

namespace TimeLog.Tests;

/// <summary>The shell: pages, theme, and the menu commands, with fakes for everything that touches Windows.</summary>
public sealed class MainViewModelTests : IDisposable
{
    private readonly TestServices _app = new();
    private readonly FakeThemeService _themes = new();
    private readonly FakeBackupService _backups = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeUpdateService _updates = new();
    private readonly FakeFolderOpener _folders = new();

    public void Dispose() => _app.Dispose();

    private MainViewModel Create()
        => new(_app.Timer(), _app.Report(), _app.ProjectsPage(), _app.Settings, _themes, _backups, _app.Files, _dialogs,
               _updates, _folders, _app.Paths, _app.Clock);

    [Fact]
    public async Task Showing_a_page_puts_it_on_screen_and_loads_it()
    {
        var vm = Create();

        await vm.ShowReportCommand.ExecuteAsync(null);

        Assert.Same(vm.Report, vm.CurrentPage);
        Assert.StartsWith("Week of ", vm.Report.WeekTitle, StringComparison.Ordinal);
    }

    [Fact]
    public void Switching_to_dark_applies_the_theme_and_remembers_it()
    {
        var vm = Create();
        Assert.False(vm.IsDarkTheme);

        vm.IsDarkTheme = true;

        Assert.Equal(new[] { UserSettings.DarkTheme }, _themes.Applied);
        Assert.Equal(UserSettings.DarkTheme, _app.Settings.Load().Theme);
        Assert.True(Create().IsDarkTheme);   // the next start reads it back
    }

    [Fact]
    public async Task Back_up_asks_where_then_copies_the_data_there()
    {
        var vm = Create();
        _app.Files.Answer = @"D:\Backups\timelog.db";

        await vm.BackUpCommand.ExecuteAsync(null);

        var today = _app.Clock.UtcNow.ToLocalTime().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal($"timelog-backup-{today}.db", Assert.Single(_app.Files.Suggested));
        Assert.Equal(new[] { @"D:\Backups\timelog.db" }, _backups.Targets);
        Assert.Equal(@"Backed up to D:\Backups\timelog.db", vm.Status);
    }

    [Fact]
    public async Task A_canceled_backup_copies_nothing()
    {
        var vm = Create();
        _app.Files.Answer = null;

        await vm.BackUpCommand.ExecuteAsync(null);

        Assert.Empty(_backups.Targets);
        Assert.Equal("Ready", vm.Status);
    }

    [Fact]
    public void Open_log_folder_opens_the_logs_folder_in_the_data_folder()
    {
        var vm = Create();

        vm.OpenLogFolderCommand.Execute(null);

        Assert.Equal(new[] { _app.Paths.LogsFolder }, _folders.Opened);
    }

    [Fact]
    public async Task Install_is_offered_only_after_a_check_finds_a_new_version_and_the_user_agrees()
    {
        var vm = Create();
        Assert.False(vm.InstallUpdateCommand.CanExecute(null));

        _updates.Result = new UpdateCheck(true, "Version 1.1.0 is ready to install.");
        await vm.CheckForUpdatesCommand.ExecuteAsync(null);
        Assert.Equal("Version 1.1.0 is ready to install.", vm.Status);
        Assert.True(vm.InstallUpdateCommand.CanExecute(null));

        _dialogs.Answer = false;
        await vm.InstallUpdateCommand.ExecuteAsync(null);
        Assert.Equal(0, _updates.Installs);

        _dialogs.Answer = true;
        await vm.InstallUpdateCommand.ExecuteAsync(null);
        Assert.Equal(1, _updates.Installs);
    }
}
