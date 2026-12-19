using InventoryDesk.App.Services;

namespace InventoryDesk.Tests.Services;

/// <summary>usersettings.json: saved for next time, written safely, and never a reason to fail at start-up.</summary>
public sealed class UserSettingsStoreTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly UserSettingsStore _store;

    public UserSettingsStoreTests() => _store = new UserSettingsStore(_folder.AppPaths);

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void With_no_file_yet_the_defaults_are_used()
        => Assert.Equal(new UserSettings(), _store.Load());

    [Fact]
    public void What_is_saved_comes_back_next_time()
    {
        _store.Save(new UserSettings { LowStockOnly = true });

        var nextStart = new UserSettingsStore(_folder.AppPaths);   // a new store, as after a restart

        Assert.True(nextStart.Load().LowStockOnly);
    }

    [Fact]
    public void Saving_leaves_only_the_finished_file_behind()
    {
        _store.Save(new UserSettings { LowStockOnly = true });
        _store.Save(new UserSettings { LowStockOnly = false });

        Assert.True(File.Exists(_folder.AppPaths.UserSettingsFile));
        Assert.False(File.Exists(_folder.AppPaths.UserSettingsFile + ".tmp"));
        Assert.False(_store.Load().LowStockOnly);
    }

    [Fact]
    public void A_damaged_file_gives_the_defaults_instead_of_a_crash()
    {
        File.WriteAllText(_folder.AppPaths.UserSettingsFile, "{ \"LowStockOnly\": tru");   // cut off half-way

        Assert.Equal(new UserSettings(), _store.Load());
    }
}
