using InventoryDesk.App.Backups;
using InventoryDesk.App.Products;
using InventoryDesk.App.Services;
using InventoryDesk.Core.Backups;
using InventoryDesk.Core.Common;
using InventoryDesk.Tests.Fakes;

namespace InventoryDesk.Tests.Backups;

/// <summary>The restore screen without a window: a fake backup service and a fake "user" answering the question.</summary>
public sealed class RestoreViewModelTests : IDisposable
{
    private static readonly BackupFile Daily = new(
        @"C:\Data\backups\inventory-20260301-080000-daily.db", new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc), BackupReasons.Daily, 8192);

    private readonly FakeBackupService _backups = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeNavigationService _navigation = new();
    private readonly FakeProductRepository _products = new();
    private readonly TempFolder _folder = new();
    private readonly RestoreViewModel _screen;

    public RestoreViewModelTests()
    {
        var settings = new UserSettingsStore(_folder.AppPaths);
        _navigation.Register(() => new ProductListViewModel(new FakeProductQueries(_products), _navigation, settings)
        {
            SearchDelay = TimeSpan.Zero,
        });
        _screen = new RestoreViewModel(_backups, _dialogs, _navigation);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task With_no_backups_it_says_how_to_make_one()
    {
        await _screen.LoadCommand.ExecuteAsync(null);

        Assert.Empty(_screen.Backups);
        Assert.Equal("There are no backups yet. Press Back up now to make one.", _screen.Error);
    }

    [Fact]
    public async Task Restore_is_off_until_a_backup_is_selected()
    {
        _backups.Backups.Add(Daily);
        await _screen.LoadCommand.ExecuteAsync(null);
        Assert.False(_screen.RestoreCommand.CanExecute(null));

        _screen.Selected = _screen.Backups[0];

        Assert.True(_screen.RestoreCommand.CanExecute(null));
        Assert.Equal(_backups.BackupFolder, _screen.BackupFolder);
    }

    [Fact]
    public async Task Answering_no_changes_nothing()
    {
        _backups.Backups.Add(Daily);
        await _screen.LoadCommand.ExecuteAsync(null);
        _screen.Selected = _screen.Backups[0];
        _dialogs.Answer = false;

        await _screen.RestoreCommand.ExecuteAsync(null);

        var question = Assert.Single(_dialogs.Questions);
        Assert.StartsWith("Restore the backup from ", question, StringComparison.Ordinal);
        Assert.Contains("backed up first", question, StringComparison.Ordinal);
        Assert.Empty(_backups.Restored);
        Assert.Null(_screen.Message);
    }

    [Fact]
    public async Task Answering_yes_restores_and_says_where_the_data_from_before_is()
    {
        _backups.Backups.Add(Daily);
        await _screen.LoadCommand.ExecuteAsync(null);
        _screen.Selected = _screen.Backups[0];

        await _screen.RestoreCommand.ExecuteAsync(null);

        Assert.Equal([Daily.FilePath], _backups.Restored);
        Assert.Null(_screen.Error);
        Assert.StartsWith("Restored the backup from ", _screen.Message, StringComparison.Ordinal);
        Assert.EndsWith("saved as inventory-20260302-100000-before-restore.db.", _screen.Message, StringComparison.Ordinal);
        Assert.Equal(2, _screen.Backups.Count);   // the list was reloaded: the before-restore copy is in it
        Assert.Null(_screen.Selected);
    }

    [Fact]
    public async Task A_refused_backup_shows_why()
    {
        _backups.Backups.Add(Daily);
        await _screen.LoadCommand.ExecuteAsync(null);
        _screen.Selected = _screen.Backups[0];
        _backups.Failure = new BusinessRuleException("That file is not an InventoryDesk backup. Nothing was changed.");

        await _screen.RestoreCommand.ExecuteAsync(null);

        Assert.Equal("That file is not an InventoryDesk backup. Nothing was changed.", _screen.Error);
        Assert.Null(_screen.Message);
    }

    [Fact]
    public async Task A_file_that_cannot_be_read_says_the_restore_failed()
    {
        _backups.Backups.Add(Daily);
        await _screen.LoadCommand.ExecuteAsync(null);
        _screen.Selected = _screen.Backups[0];
        _backups.Failure = new IOException("The file is in use.");

        await _screen.RestoreCommand.ExecuteAsync(null);

        Assert.Equal("The restore failed: The file is in use.", _screen.Error);
    }

    [Fact]
    public async Task Back_returns_to_the_product_list()
    {
        await _screen.BackCommand.ExecuteAsync(null);

        Assert.IsType<ProductListViewModel>(_navigation.Current);
    }
}
