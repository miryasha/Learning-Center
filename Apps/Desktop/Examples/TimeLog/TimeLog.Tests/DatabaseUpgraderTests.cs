using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using TimeLog.Data;

namespace TimeLog.Tests;

/// <summary>Back up, then migrate, then WAL mode: tested with real files in a temporary folder.</summary>
public sealed class DatabaseUpgraderTests : IDisposable
{
    private readonly TestFolder _folder = new();
    private readonly AppPaths _paths;
    private readonly IDbContextFactory<TimeLogDbContext> _factory;

    public DatabaseUpgraderTests()
    {
        _paths = new AppPaths(_folder.Path);
        _factory = new FileFactory(new SqliteConnectionStringBuilder { DataSource = _paths.DatabaseFile }.ToString());
    }

    public void Dispose() => _folder.Dispose();

    private DatabaseUpgrader Upgrader() => new(_factory, new BackupService(_paths), _paths, NullLogger<DatabaseUpgrader>.Instance);

    private string[] Backups() => Directory.Exists(_paths.BackupsFolder) ? Directory.GetFiles(_paths.BackupsFolder) : [];

    private static long Count(string file, string table)
    {
        using var connection = new SqliteConnection($"Data Source={file};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table}";
        return (long)command.ExecuteScalar()!;
    }

    private string JournalMode(string? set = null)
    {
        using var connection = new SqliteConnection($"Data Source={_paths.DatabaseFile};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = set is null ? "PRAGMA journal_mode;" : $"PRAGMA journal_mode={set};";
        return (string)command.ExecuteScalar()!;
    }

    [Fact]
    public async Task A_new_install_creates_the_database_in_WAL_mode_without_a_backup()
    {
        var result = await Upgrader().UpgradeAsync();

        Assert.Equal(2, result.AppliedMigrations.Count);
        Assert.Null(result.BackupPath);
        Assert.Empty(Backups());
        SqliteConnection.ClearAllPools();
        Assert.Equal("wal", JournalMode());
    }

    [Fact]
    public async Task A_database_not_in_WAL_mode_is_switched_to_it()
    {
        await Upgrader().UpgradeAsync();
        SqliteConnection.ClearAllPools();
        Assert.Equal("delete", JournalMode(set: "DELETE"));   // for example a backup copied back by hand

        await Upgrader().UpgradeAsync();

        SqliteConnection.ClearAllPools();
        Assert.Equal("wal", JournalMode());
    }

    [Fact]
    public async Task An_older_database_is_backed_up_before_it_is_migrated_and_keeps_its_data()
    {
        // A user still on the first version: only InitialCreate applied, with one project in it.
        await using (var db = await _factory.CreateDbContextAsync())
        {
            await db.GetService<IMigrator>().MigrateAsync("InitialCreate");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO Projects (Name, Color) VALUES ('Website', '#5B34C9')");
        }

        var result = await Upgrader().UpgradeAsync();

        Assert.Equal("AddProjectArchive", Assert.Single(result.AppliedMigrations).Split('_', 2)[1]);
        var backup = Assert.Single(Backups());
        Assert.Equal(result.BackupPath, backup);
        Assert.Equal(1, Count(backup, "Projects"));   // the copy holds the old data...
        await using var upgraded = await _factory.CreateDbContextAsync();
        Assert.False(Assert.Single(upgraded.Projects).IsArchived);   // ...and the upgraded database kept it
    }

    [Fact]
    public async Task An_up_to_date_database_is_left_alone()
    {
        await Upgrader().UpgradeAsync();

        var second = await Upgrader().UpgradeAsync();

        Assert.Empty(second.AppliedMigrations);
        Assert.Empty(Backups());
    }

    private sealed class FileFactory(string connectionString) : IDbContextFactory<TimeLogDbContext>
    {
        public TimeLogDbContext CreateDbContext()
            => new(new DbContextOptionsBuilder<TimeLogDbContext>().UseSqlite(connectionString).Options);
    }
}
