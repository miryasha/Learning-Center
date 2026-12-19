using InventoryDesk.App.Backups;
using InventoryDesk.App.Products;
using InventoryDesk.App.Services;
using InventoryDesk.App.Shell;
using InventoryDesk.App.Stock;
using InventoryDesk.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryDesk.Tests;

/// <summary>
/// Builds the app's real container (App.BuildHost) and asks it for every screen. Catches a forgotten registration
/// in the test run, instead of when a user clicks the button that opens that screen. Also checks where the app keeps
/// its files, and the name that keeps a second copy out.
/// </summary>
public sealed class CompositionTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "InventoryDesk.Tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Every_screen_and_the_upgrader_can_be_created_from_the_container()
    {
        Directory.CreateDirectory(_folder);
        using var host = App.App.BuildHost([], new AppPaths(_folder));

        Assert.NotNull(host.Services.GetRequiredService<ShellViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<ProductListViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<ProductEditorViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<ProductImportViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<StockMovementViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<RestoreViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<DatabaseUpgrader>());
    }

    [Fact]
    public void Shipped_settings_reach_the_database_options_through_IOptions()
    {
        var paths = new AppPaths(_folder);

        using (var shipped = App.App.BuildHost([], paths))
            Assert.Equal(10, shipped.Services.GetRequiredService<DatabaseOptions>().BackupsToKeep);   // appsettings.json

        using var changed = App.App.BuildHost(["--Inventory:BackupsToKeep=3"], paths);   // any setting can be overridden
        var options = changed.Services.GetRequiredService<DatabaseOptions>();
        Assert.Equal(3, options.BackupsToKeep);
        Assert.Equal(paths.DatabaseFile, options.DatabasePath);
        Assert.Equal(paths.BackupsFolder, options.BackupFolder);
    }

    [Fact]
    public void A_data_dir_argument_wins_over_the_default_folder()
    {
        var paths = AppPaths.Resolve(["--data-dir", _folder]);

        Assert.Equal(Path.GetFullPath(_folder), paths.Root);
        Assert.Equal(Path.Combine(paths.Root, "inventory.db"), paths.DatabaseFile);
        Assert.Equal(Path.Combine(paths.Root, "usersettings.json"), paths.UserSettingsFile);
        Assert.True(Directory.Exists(paths.LogsFolder));
    }

    [Fact]
    public void The_environment_variable_is_used_when_there_is_no_argument()
    {
        var before = Environment.GetEnvironmentVariable(AppPaths.DataFolderVariable);
        try
        {
            Environment.SetEnvironmentVariable(AppPaths.DataFolderVariable, _folder);

            Assert.Equal(Path.GetFullPath(_folder), AppPaths.Resolve([]).Root);
        }
        finally
        {
            Environment.SetEnvironmentVariable(AppPaths.DataFolderVariable, before);
        }
    }

    [Fact]
    public void The_normal_data_folder_is_under_LocalAppData_company_then_product()
    {
        var expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Contoso", "InventoryDesk");

        // DefaultRoot only works the path out: a test must never create (or touch) the real data folder.
        Assert.Equal(expected, AppPaths.DefaultRoot("Contoso", "InventoryDesk"));
    }

    [Fact]
    public void One_copy_per_data_folder_whatever_the_letter_case()
    {
        var other = _folder + "-other";
        try
        {
            var name = App.App.SingleInstanceName(new AppPaths(_folder));

            Assert.StartsWith(@"Local\Contoso.InventoryDesk.", name, StringComparison.Ordinal);
            Assert.Equal(name, App.App.SingleInstanceName(new AppPaths(_folder.ToUpperInvariant())));
            Assert.NotEqual(name, App.App.SingleInstanceName(new AppPaths(other)));
        }
        finally
        {
            Directory.Delete(other, recursive: true);
        }
    }
}
