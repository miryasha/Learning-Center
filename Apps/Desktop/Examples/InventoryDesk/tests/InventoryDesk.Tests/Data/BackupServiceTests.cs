using System.Globalization;
using InventoryDesk.Core.Backups;
using InventoryDesk.Core.Common;
using InventoryDesk.Data;
using InventoryDesk.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;

namespace InventoryDesk.Tests.Data;

/// <summary>Backups and restore with real SQLite files in a temporary folder (module 13).</summary>
public sealed class BackupServiceTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly FakeClock _clock = new();
    private readonly DatabaseOptions _options;
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly BackupService _backups;

    public BackupServiceTests()
    {
        _options = new DatabaseOptions(_folder.File("inventory.db"), _folder.File("backups"), BackupsToKeep: 5);
        _factory = new FileContextFactory(_options.ConnectionString);
        _backups = new BackupService(_options, _factory, _clock, NullLogger<BackupService>.Instance);
    }

    public void Dispose()
    {
        _backups.Dispose();
        _folder.Dispose();
    }

    /// <summary>The live database, fully migrated, with these products in it.</summary>
    private async Task CreateDatabaseAsync(params string[] skus)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();
        await AddProductsAsync(db, skus);
    }

    private static async Task AddProductsAsync(AppDbContext db, params string[] skus)
    {
        foreach (var sku in skus)
        {
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO Products (Name, Sku, Quantity, ReorderLevel) VALUES ({"Product " + sku}, {sku}, 10, 5)");
        }
    }

    private async Task<List<string>> LiveSkusAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Products.OrderBy(p => p.Sku).Select(p => p.Sku).ToListAsync();
    }

    /// <summary>Asks SQLite something about a database file, without keeping it open afterwards.</summary>
    private static string Ask(string file, string sql)
    {
        using var connection = new SqliteConnection($"Data Source={file};Mode=ReadOnly;Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture)!;
    }

    [Fact]
    public async Task A_backup_is_named_with_the_time_and_the_reason()
    {
        await CreateDatabaseAsync("AB-100");

        var first = await _backups.BackUpNowAsync(BackupReasons.Manual);
        var second = await _backups.BackUpNowAsync(BackupReasons.Manual);   // the same second

        Assert.Equal("inventory-20260302-093000-manual.db", Path.GetFileName(first));
        Assert.Equal("inventory-20260302-093000-manual-2.db", Path.GetFileName(second));
        Assert.All(await _backups.ListAsync(), b => Assert.Equal(BackupReasons.Manual, b.Reason));
    }

    [Fact]
    public async Task A_backup_passes_SQLites_integrity_check_and_holds_every_row()
    {
        await CreateDatabaseAsync("AB-100", "EF-007");

        var backup = await _backups.BackUpNowAsync(BackupReasons.Manual);

        Assert.Equal("ok", Ask(backup!, "PRAGMA integrity_check;"));
        Assert.Equal("2", Ask(backup!, "SELECT COUNT(*) FROM Products;"));
    }

    [Fact]
    public async Task A_backup_waits_a_moment_for_a_database_that_is_locked_right_now()
    {
        // SQLite locks the whole file for a moment now and then, for example while the last connection closes and tidies
        // up its WAL file. A backup that starts in that moment must wait for the lock, not fail with "database is locked".
        await CreateDatabaseAsync("AB-100");
        SqliteConnection.ClearAllPools();   // the lock below needs the file to itself

        var holder = new SqliteConnection($"Data Source={_options.DatabasePath};Pooling=False");
        holder.Open();
        using (var take = holder.CreateCommand())
        {
            // Exclusive locking mode keeps the write lock after the transaction, until the connection closes.
            take.CommandText = "PRAGMA locking_mode = EXCLUSIVE; BEGIN EXCLUSIVE; COMMIT;";
            take.ExecuteNonQuery();
        }

        var waited = System.Diagnostics.Stopwatch.StartNew();
        var release = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            holder.Dispose();
        });

        string? backup;
        try
        {
            backup = await _backups.BackUpNowAsync(BackupReasons.Manual);
        }
        finally
        {
            await release;   // let go of the file whatever happened, so the folder can be deleted
        }

        Assert.Equal("1", Ask(backup!, "SELECT COUNT(*) FROM Products;"));
        Assert.True(waited.Elapsed >= TimeSpan.FromMilliseconds(400), "The lock was not held: this test proves nothing.");
    }

    [Fact]
    public async Task Before_the_first_start_there_is_nothing_to_back_up()
    {
        Assert.Null(await _backups.BackUpNowAsync(BackupReasons.Manual));
        Assert.Null(await _backups.BackUpIfDueAsync());
        Assert.False(Directory.Exists(_options.BackupFolder));
    }

    [Fact]
    public async Task A_daily_backup_is_made_only_when_the_newest_backup_is_a_day_old()
    {
        await CreateDatabaseAsync("AB-100");

        var first = await _backups.BackUpIfDueAsync();   // no backup yet: due
        Assert.EndsWith("-daily.db", first, StringComparison.Ordinal);

        File.SetLastWriteTimeUtc(first!, _clock.UtcNow.AddHours(-23));
        Assert.Null(await _backups.BackUpIfDueAsync());   // 23 hours old: not due

        File.SetLastWriteTimeUtc(first!, _clock.UtcNow.AddHours(-25));
        var next = await _backups.BackUpIfDueAsync();     // 25 hours old: due
        Assert.NotNull(next);
        Assert.Equal(2, (await _backups.ListAsync()).Count);
    }

    [Fact]
    public async Task Backups_from_version_1_are_listed_without_a_reason()
    {
        await CreateDatabaseAsync("AB-100");
        Directory.CreateDirectory(_options.BackupFolder);
        var old = Path.Combine(_options.BackupFolder, "inventory-20250101-120000.db");
        File.Copy(_options.DatabasePath, old);
        File.SetLastWriteTimeUtc(old, new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        await _backups.BackUpNowAsync(BackupReasons.BeforeRestore);

        var list = await _backups.ListAsync();

        Assert.Equal([BackupReasons.BeforeRestore, ""], list.Select(b => b.Reason));   // newest first
        Assert.All(list, b => Assert.True(b.Bytes > 0));
    }

    [Fact]
    public async Task A_reason_that_cannot_go_in_a_file_name_is_refused()
    {
        await CreateDatabaseAsync("AB-100");

        await Assert.ThrowsAsync<ArgumentException>(() => _backups.BackUpNowAsync("Before restore!"));
    }

    [Fact]
    public async Task Restore_brings_the_backup_back_and_keeps_a_copy_of_the_data_from_before()
    {
        await CreateDatabaseAsync("AB-100");
        var backup = await _backups.BackUpNowAsync(BackupReasons.Manual);
        await using (var db = await _factory.CreateDbContextAsync())
            await AddProductsAsync(db, "EF-007");   // a change after the backup
        _clock.UtcNow = _clock.UtcNow.AddMinutes(5);

        var safetyCopy = await _backups.RestoreAsync(backup!);

        Assert.Equal(["AB-100"], await LiveSkusAsync());
        Assert.Equal("inventory-20260302-093500-before-restore.db", Path.GetFileName(safetyCopy));
        Assert.Equal("2", Ask(safetyCopy!, "SELECT COUNT(*) FROM Products;"));   // undo is possible
        Assert.Equal("ok", Ask(_options.DatabasePath, "PRAGMA integrity_check;"));
    }

    [Fact]
    public async Task A_backup_from_an_older_version_is_brought_up_to_date_when_restored()
    {
        await CreateDatabaseAsync("AB-100");

        // A backup made by version 1: only the first migration, one product.
        var old = _folder.File("old-version.db");
        await using (var db = new FileContextFactory($"Data Source={old};Pooling=False").CreateDbContext())
        {
            await db.GetService<IMigrator>().MigrateAsync("InitialCreate");
            await AddProductsAsync(db, "OLD-1");
        }

        await _backups.RestoreAsync(old);

        Assert.Equal(["OLD-1"], await LiveSkusAsync());
        await using var live = await _factory.CreateDbContextAsync();
        Assert.Empty(await live.Database.GetPendingMigrationsAsync());
        Assert.Equal(0, await live.StockMovements.CountAsync());   // the table the newer migration adds is there
    }

    [Fact]
    public async Task A_file_that_is_not_a_database_is_refused_and_nothing_changes()
    {
        await CreateDatabaseAsync("AB-100");
        var notes = _folder.WriteLines("notes.db", "This is a text file, not a database.");

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _backups.RestoreAsync(notes));

        Assert.Equal("That file is not an InventoryDesk backup. Nothing was changed.", refused.Message);
        Assert.Equal(["AB-100"], await LiveSkusAsync());
        Assert.Empty(await _backups.ListAsync());   // not even the before-restore copy: nothing was started
    }

    [Fact]
    public async Task A_database_from_another_program_is_refused()
    {
        await CreateDatabaseAsync("AB-100");
        var other = _folder.File("other-program.db");
        using (var connection = new SqliteConnection($"Data Source={other};Pooling=False"))
        {
            connection.Open();
            using var create = connection.CreateCommand();
            create.CommandText = "CREATE TABLE Customers (Id INTEGER PRIMARY KEY, Name TEXT);";
            create.ExecuteNonQuery();
        }

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _backups.RestoreAsync(other));

        Assert.Equal("That file is not an InventoryDesk backup. Nothing was changed.", refused.Message);
        Assert.Equal(["AB-100"], await LiveSkusAsync());
    }

    [Fact]
    public async Task A_damaged_backup_is_refused_and_nothing_changes()
    {
        await CreateDatabaseAsync("AB-100");
        var damaged = await _backups.BackUpNowAsync(BackupReasons.Manual);

        // Scribble over the second page (a table's first page): the file still opens, but its contents are broken.
        await using (var file = new FileStream(damaged!, FileMode.Open, FileAccess.Write))
        {
            file.Position = 4096;
            file.Write(Enumerable.Repeat((byte)0xFF, 64).ToArray());
        }

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _backups.RestoreAsync(damaged!));

        Assert.EndsWith("Nothing was changed.", refused.Message, StringComparison.Ordinal);
        Assert.Equal(["AB-100"], await LiveSkusAsync());
        Assert.Single(await _backups.ListAsync());   // no before-restore copy
    }

    [Fact]
    public async Task A_canceled_backup_writes_no_file()
    {
        await CreateDatabaseAsync("AB-100");
        using var canceled = new CancellationTokenSource();
        await canceled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _backups.BackUpNowAsync(BackupReasons.Manual, canceled.Token));
        Assert.Empty(await _backups.ListAsync());
    }
}
