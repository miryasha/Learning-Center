using TimeLog.Data;

namespace TimeLog.Tests;

/// <summary>Where the files go, and which copies of the app count as "the same app" for the single-instance check.</summary>
public sealed class AppPathsTests : IDisposable
{
    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void The_default_folder_is_Contoso_TimeLog_in_LocalAppData()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(Path.Combine(localAppData, "Contoso", "TimeLog"), AppPaths.DefaultDataFolder);
    }

    [Fact]
    public void A_data_dir_argument_wins_and_names_every_file()
    {
        var paths = AppPaths.Resolve(["--data-dir", _folder.Path]);

        Assert.Equal(Path.GetFullPath(_folder.Path), paths.DataFolder);
        Assert.Equal(Path.Combine(paths.DataFolder, "timelog.db"), paths.DatabaseFile);
        Assert.Equal(Path.Combine(paths.DataFolder, "logs"), paths.LogsFolder);
        Assert.Equal(Path.Combine(paths.DataFolder, "usersettings.json"), paths.UserSettingsFile);
    }

    [Fact]
    public void The_default_folder_uses_the_mutex_name_from_the_course()
    {
        Assert.Equal(@"Local\Contoso.TimeLog", new AppPaths(Path.GetFullPath(AppPaths.DefaultDataFolder)).SingleInstanceName);
    }

    [Fact]
    public void Another_data_folder_gets_its_own_mutex_name_so_a_test_copy_can_run_beside_the_real_one()
    {
        var test = new AppPaths(_folder.Path);
        var again = new AppPaths(_folder.Path.ToUpperInvariant());
        var other = new AppPaths(_folder.Path + "-other");

        Assert.StartsWith(@"Local\Contoso.TimeLog.", test.SingleInstanceName, StringComparison.Ordinal);
        Assert.Equal(test.SingleInstanceName, again.SingleInstanceName);   // Windows paths ignore case
        Assert.NotEqual(test.SingleInstanceName, other.SingleInstanceName);
    }
}
