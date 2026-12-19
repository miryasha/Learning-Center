using Microsoft.Extensions.Logging.Abstractions;
using TimeLog.Data;
using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.Tests;

/// <summary>usersettings.json: read back what was saved; never crash on a missing or damaged file; never half-write it.</summary>
public sealed class UserSettingsStoreTests : IDisposable
{
    private readonly TestFolder _folder = new();
    private readonly UserSettingsStore _store;
    private readonly AppPaths _paths;

    public UserSettingsStoreTests()
    {
        _paths = new AppPaths(_folder.Path);
        _store = new UserSettingsStore(_paths, NullLogger<UserSettingsStore>.Instance);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Without_a_file_the_defaults_are_used()
    {
        var settings = _store.Load();

        Assert.Equal(UserSettings.LightTheme, settings.Theme);
        Assert.Null(settings.LastProjectId);
    }

    [Fact]
    public void Saved_settings_are_read_back()
    {
        Assert.True(_store.Save(new UserSettings { Theme = UserSettings.DarkTheme, LastProjectId = 7 }));

        var settings = _store.Load();

        Assert.Equal(UserSettings.DarkTheme, settings.Theme);
        Assert.Equal(7, settings.LastProjectId);
    }

    [Fact]
    public void A_damaged_file_gives_the_defaults_instead_of_a_crash()
    {
        File.WriteAllText(_paths.UserSettingsFile, "{ this is not json");

        var settings = _store.Load();

        Assert.Equal(new UserSettings(), settings);
    }

    [Fact]
    public void Saving_replaces_the_file_and_leaves_no_temporary_file()
    {
        _store.Save(new UserSettings { Theme = UserSettings.DarkTheme });

        _store.Save(new UserSettings { Theme = UserSettings.LightTheme });

        Assert.Equal(new[] { _paths.UserSettingsFile }, Directory.GetFiles(_folder.Path));
        Assert.Equal(UserSettings.LightTheme, _store.Load().Theme);
    }

    [Fact]
    public void A_failed_save_returns_false_instead_of_crashing()
    {
        Directory.CreateDirectory(_paths.UserSettingsFile);   // a folder where the file should be: the write must fail

        var saved = _store.Save(new UserSettings { Theme = UserSettings.DarkTheme });

        Assert.False(saved);
    }
}
