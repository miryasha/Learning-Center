using InventoryDesk.App.Backups;
using InventoryDesk.App.Shell;
using InventoryDesk.Core.Backups;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Shell;

/// <summary>The header's backup buttons and the start-up daily backup, as the status line reports them.</summary>
public sealed class ShellViewModelTests
{
    private readonly FakeBackupService _backups = new();
    private readonly FakeNavigationService _navigation = new();
    private readonly ShellViewModel _shell;

    public ShellViewModelTests()
    {
        _navigation.Register(() => new RestoreViewModel(_backups, new FakeDialogService(), _navigation));
        _shell = new ShellViewModel(_backups, _navigation);
    }

    [Fact]
    public async Task Back_up_now_makes_a_manual_backup_and_says_where_it_is()
    {
        await _shell.BackUpNowCommand.ExecuteAsync(null);

        Assert.Equal([BackupReasons.Manual], _backups.Reasons);
        Assert.Equal(@"Backed up to C:\Data\backups\inventory-20260302-093000-manual.db", _shell.Status);
    }

    [Fact]
    public async Task Back_up_now_with_no_data_yet_says_so()
    {
        _backups.NextBackup = null;

        await _shell.BackUpNowCommand.ExecuteAsync(null);

        Assert.Equal("There is nothing to back up yet.", _shell.Status);
    }

    [Fact]
    public async Task A_failed_backup_is_reported_not_thrown()
    {
        _backups.Failure = new IOException("There is not enough space on the disk.");

        await _shell.BackUpNowCommand.ExecuteAsync(null);

        Assert.Equal("Backup failed: There is not enough space on the disk.", _shell.Status);
    }

    [Fact]
    public async Task The_daily_backup_is_mentioned_only_when_one_was_made()
    {
        await _shell.BackUpIfDueCommand.ExecuteAsync(null);
        Assert.Equal("Ready", _shell.Status);   // none was due: stay quiet

        _backups.DueBackup = @"C:\Data\backups\inventory-20260302-093000-daily.db";
        await _shell.BackUpIfDueCommand.ExecuteAsync(null);
        Assert.Equal(@"Daily backup saved to C:\Data\backups\inventory-20260302-093000-daily.db", _shell.Status);
    }

    [Fact]
    public async Task Restore_from_backup_opens_the_restore_screen_with_the_list_loaded()
    {
        _backups.Backups.Add(new BackupFile(@"C:\Data\backups\inventory-20260302-093000-manual.db", DateTime.UtcNow, BackupReasons.Manual, 4096));

        await _shell.RestoreCommand.ExecuteAsync(null);

        var screen = Assert.IsType<RestoreViewModel>(_navigation.Current);
        Assert.Single(screen.Backups);
    }
}
