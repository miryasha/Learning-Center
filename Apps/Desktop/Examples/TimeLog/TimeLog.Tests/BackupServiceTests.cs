using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TimeLog.Data;
using TimeLog.Services;

namespace TimeLog.Tests;

/// <summary>VACUUM INTO copies, written to real files while the database is open.</summary>
public sealed class BackupServiceTests : IDisposable
{
    private readonly TestFolder _folder = new();
    private readonly AppPaths _paths;
    private readonly BackupService _backups;

    public BackupServiceTests()
    {
        _paths = new AppPaths(_folder.Path);
        _backups = new BackupService(_paths);
        using var db = new TimeLogDbContext(new DbContextOptionsBuilder<TimeLogDbContext>().UseSqlite($"Data Source={_paths.DatabaseFile}").Options);
        db.Database.Migrate();
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        db.Database.ExecuteSqlRaw("INSERT INTO Projects (Name, Color, IsArchived) VALUES ('Website', '#5B34C9', 0)");
    }

    public void Dispose() => _folder.Dispose();

    private static long ProjectCount(string file)
    {
        using var connection = new SqliteConnection($"Data Source={file};Mode=ReadOnly;Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Projects";
        return (long)command.ExecuteScalar()!;
    }

    [Fact]
    public async Task Back_up_my_data_writes_a_copy_with_the_same_data_where_the_user_chose()
    {
        var target = _folder.File(Path.Combine("USB stick", "timelog-backup.db"));

        await _backups.SaveCopyAsAsync(target);

        Assert.Equal(1, ProjectCount(target));
        Assert.False(File.Exists(target + ".tmp"));
    }

    [Fact]
    public async Task A_copy_waits_a_moment_for_a_database_that_is_locked_right_now()
    {
        // SQLite locks the whole file for a moment now and then, for example while the last connection closes and tidies
        // up its WAL file. VACUUM INTO is an ordinary command, and Microsoft.Data.Sqlite retries a command on a locked file.
        SqliteConnection.ClearAllPools();   // the lock below needs the file to itself
        var holder = new SqliteConnection($"Data Source={_paths.DatabaseFile};Pooling=False");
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

        var target = _folder.File("while-locked.db");
        try
        {
            await _backups.SaveCopyAsAsync(target);
        }
        finally
        {
            await release;   // let go of the file whatever happened, so the folder can be deleted
        }

        Assert.Equal(1, ProjectCount(target));
        Assert.True(waited.Elapsed >= TimeSpan.FromMilliseconds(400), "The lock was not held: this test proves nothing.");
    }

    [Fact]
    public async Task A_file_the_user_chose_to_replace_is_replaced()
    {
        var target = _folder.File("old-backup.db");
        await File.WriteAllTextAsync(target, "an old file");

        await _backups.SaveCopyAsAsync(target);

        Assert.Equal(1, ProjectCount(target));
    }

    [Fact]
    public async Task The_live_database_cannot_be_the_target()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _backups.SaveCopyAsAsync(_paths.DatabaseFile));

        Assert.Equal("Choose another file: that one is TimeLog's own database.", refused.Message);
    }

    [Fact]
    public void Only_the_newest_upgrade_backups_are_kept()
    {
        for (var i = 0; i < BackupService.UpgradeBackupsToKeep + 2; i++)
            _backups.BackUpBeforeUpgrade();

        Assert.Equal(BackupService.UpgradeBackupsToKeep, Directory.GetFiles(_paths.BackupsFolder).Length);
    }
}
