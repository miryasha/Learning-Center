using InventoryDesk.Core.Backups;
using InventoryDesk.Data;
using InventoryDesk.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;

namespace InventoryDesk.Tests.Data;

/// <summary>Back up, then migrate: tested with real files in a temporary folder.</summary>
public sealed class DatabaseUpgraderTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "InventoryDesk.Tests", Guid.NewGuid().ToString("N"));
    private readonly DatabaseOptions _options;
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly FakeClock _clock = new();
    private readonly BackupService _backups;

    public DatabaseUpgraderTests()
    {
        _options = new DatabaseOptions(Path.Combine(_folder, "inventory.db"), Path.Combine(_folder, "backups"), BackupsToKeep: 3);
        _factory = new FileContextFactory(_options.ConnectionString);
        _backups = new BackupService(_options, _factory, _clock, NullLogger<BackupService>.Instance);
    }

    public void Dispose()
    {
        _backups.Dispose();
        SqliteConnection.ClearAllPools();   // pooled connections keep the file open
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private DatabaseUpgrader Upgrader()
        => new(_factory, _backups, _options, NullLogger<DatabaseUpgrader>.Instance);

    private string[] Backups()
        => Directory.Exists(_options.BackupFolder) ? Directory.GetFiles(_options.BackupFolder) : [];

    [Fact]
    public async Task A_new_install_creates_the_database_without_a_backup()
    {
        var result = await Upgrader().UpgradeAsync();

        Assert.True(File.Exists(_options.DatabasePath));
        Assert.NotEmpty(result.AppliedMigrations);
        Assert.Null(result.BackupPath);
        Assert.Empty(Backups());
    }

    [Fact]
    public async Task An_older_database_is_backed_up_before_it_is_migrated()
    {
        // Simulate a user still on version 1: only the first migration applied, with one product in it.
        Directory.CreateDirectory(_folder);
        await using (var db = await _factory.CreateDbContextAsync())
        {
            await db.GetService<IMigrator>().MigrateAsync("InitialCreate");
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO Products (Name, Sku, Quantity, ReorderLevel) VALUES ('Bolt', 'AB-100', 10, 5)");
        }

        var result = await Upgrader().UpgradeAsync();

        Assert.Equal("AddStockMovements", Assert.Single(result.AppliedMigrations).Split('_', 2)[1]);
        var backup = Assert.Single(Backups());
        Assert.Equal(result.BackupPath, backup);
        Assert.Equal("inventory-20260302-093000-before-migration.db", Path.GetFileName(backup));   // the time and the reason

        // The backup holds the old data, and the upgraded database kept it too.
        using var copy = new SqliteConnection($"Data Source={backup};Pooling=False");
        copy.Open();
        using var count = copy.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Products";
        Assert.Equal(1L, count.ExecuteScalar());

        await using var upgraded = await _factory.CreateDbContextAsync();
        Assert.Equal(1, await upgraded.Products.CountAsync());
    }

    [Fact]
    public async Task An_up_to_date_database_is_left_alone()
    {
        await Upgrader().UpgradeAsync();

        var second = await Upgrader().UpgradeAsync();

        Assert.Empty(second.AppliedMigrations);
        Assert.Empty(Backups());
    }

    [Fact]
    public async Task Only_the_newest_backups_are_kept()
    {
        await Upgrader().UpgradeAsync();

        for (var i = 0; i < 5; i++)
        {
            _clock.UtcNow = _clock.UtcNow.AddMinutes(1);
            await _backups.BackUpNowAsync(BackupReasons.Manual);
        }

        Assert.Equal(_options.BackupsToKeep, Backups().Length);
        Assert.Equal(
            ["inventory-20260302-093300-manual.db", "inventory-20260302-093400-manual.db", "inventory-20260302-093500-manual.db"],
            Backups().Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }
}
