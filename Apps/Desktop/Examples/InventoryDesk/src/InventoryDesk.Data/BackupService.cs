using System.Globalization;
using InventoryDesk.Core.Backups;
using InventoryDesk.Core.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryDesk.Data;

/// <summary>
/// Backs up and restores the SQLite file with SQLite's online backup API: a consistent copy even while the app has the
/// file open (File.Copy could catch it half-written, or miss changes still in the -wal file). Each copy is named with
/// the time (UTC) and the reason, for example inventory-20261218-101500-daily.db, and only the newest are kept.
/// </summary>
public sealed class BackupService(
    DatabaseOptions options,
    IDbContextFactory<AppDbContext> factory,
    IClock clock,
    ILogger<BackupService> log) : IBackupService, IDisposable
{
    /// <summary>A daily backup is due when the newest backup is older than this.</summary>
    public static readonly TimeSpan DailyInterval = TimeSpan.FromHours(24);

    /// <summary>How long a backup or restore waits for a file that SQLite has locked for a moment, before it gives up.</summary>
    private static readonly TimeSpan BusyTimeout = TimeSpan.FromSeconds(5);

    // One backup or restore at a time: the daily backup, Back up now and a restore never run over each other.
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    public string BackupFolder => options.BackupFolder;

    public async Task<string?> BackUpNowAsync(string reason, CancellationToken ct = default)
    {
        await _oneAtATime.WaitAsync(ct);
        try
        {
            return await BackUpAsync(reason, ct);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public async Task<string?> BackUpIfDueAsync(CancellationToken ct = default)
    {
        await _oneAtATime.WaitAsync(ct);
        try
        {
            var newest = NewestFirst().FirstOrDefault();
            if (newest is not null && clock.UtcNow - newest.LastWriteTimeUtc < DailyInterval)
                return null;

            return await BackUpAsync(BackupReasons.Daily, ct);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public Task<IReadOnlyList<BackupFile>> ListAsync(CancellationToken ct = default)
    {
        IReadOnlyList<BackupFile> backups = NewestFirst()
            .Select(f => new BackupFile(f.FullName, f.LastWriteTimeUtc, ReasonOf(f.Name), f.Length))
            .ToList();
        return Task.FromResult(backups);
    }

    public async Task<string?> RestoreAsync(string backupFile, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupFile);
        await _oneAtATime.WaitAsync(ct);

        // Work from a private copy: pruning after the before-restore backup below could otherwise delete the chosen file.
        var chosen = Path.Combine(Path.GetTempPath(), $"inventorydesk-restore-{Guid.NewGuid():N}.db");
        try
        {
            File.Copy(backupFile, chosen);
            await Task.Run(() => EnsureUsable(chosen), ct);   // refuse a damaged file before anything changes

            var safetyCopy = await BackUpAsync(BackupReasons.BeforeRestore, ct);

            // From here on, finish even if asked to cancel: a half-done restore is worse than a slow one.
            SqliteConnection.ClearAllPools();   // let go of the app's pooled handles on the live file
            await Task.Run(() => Copy(from: chosen, SqliteOpenMode.ReadOnly, to: options.DatabasePath), CancellationToken.None);
            SqliteConnection.ClearAllPools();

            // An older backup may miss later migrations: bring it up to the current version before any screen reads it.
            await using (var db = await factory.CreateDbContextAsync(CancellationToken.None))
                await db.Database.MigrateAsync(CancellationToken.None);

            log.LogInformation("Restored {Backup}. The data from before the restore is in {SafetyCopy}", backupFile, safetyCopy);
            return safetyCopy;
        }
        finally
        {
            DeleteTemporaryCopy(chosen);
            _oneAtATime.Release();
        }
    }

    public void Dispose() => _oneAtATime.Dispose();

    private async Task<string?> BackUpAsync(string reason, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(reason);
        if (!reason.All(c => c is (>= 'a' and <= 'z') or '-'))
            throw new ArgumentException("A backup reason is lower-case words joined by '-': it goes into the file name.", nameof(reason));

        if (!File.Exists(options.DatabasePath) || new FileInfo(options.DatabasePath).Length == 0)
            return null;   // the first start: no data to back up yet

        Directory.CreateDirectory(options.BackupFolder);
        var target = NewBackupPath(reason);

        // SQLite's "async" methods run synchronously, so the copy goes to a background thread: the window stays responsive.
        await Task.Run(() => Copy(from: options.DatabasePath, SqliteOpenMode.ReadWrite, to: target), ct);

        log.LogInformation("Backup written to {File} ({Reason})", target, reason);
        DeleteOldBackups();
        return target;
    }

    /// <summary>SQLite's backup API copies <paramref name="from"/> into <paramref name="to"/>, replacing what was there.</summary>
    private static void Copy(string from, SqliteOpenMode sourceMode, string to)
    {
        // Pooling=False: close the files for real when done, so they can be moved, synced or deleted at once.
        using var source = new SqliteConnection(ConnectionString(from, sourceMode));
        using var target = new SqliteConnection(ConnectionString(to, SqliteOpenMode.ReadWriteCreate));
        source.Open();
        target.Open();

        // SQLite locks the whole file for a moment now and then (for example while the last connection closes and tidies
        // up the WAL file). Commands wait for that on their own; the backup API does not, so tell both files to wait.
        WaitWhenBusy(source);
        WaitWhenBusy(target);
        source.BackupDatabase(target);
    }

    private static void WaitWhenBusy(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA busy_timeout = {(int)BusyTimeout.TotalMilliseconds};";
        command.ExecuteNonQuery();
    }

    /// <summary>Refuses, with a message for the user, a file that is not a healthy InventoryDesk database.</summary>
    private static void EnsureUsable(string file)
    {
        const string NotABackup = "That file is not an InventoryDesk backup. Nothing was changed.";
        try
        {
            // Mode=ReadOnly: a missing file throws, instead of being created empty and copied over the user's data.
            using var connection = new SqliteConnection(ConnectionString(file, SqliteOpenMode.ReadOnly));
            connection.Open();

            using var check = connection.CreateCommand();
            check.CommandText = "PRAGMA integrity_check;";   // answers "ok" when every page and index is sound
            var result = Convert.ToString(check.ExecuteScalar(), CultureInfo.InvariantCulture);
            if (result != "ok")
                throw new BusinessRuleException($"That backup is damaged ({result}). Nothing was changed.");

            using var products = connection.CreateCommand();
            products.CommandText = "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'Products';";
            if (Convert.ToInt64(products.ExecuteScalar(), CultureInfo.InvariantCulture) != 1)
                throw new BusinessRuleException(NotABackup);
        }
        catch (SqliteException ex)   // for example "file is not a database"
        {
            throw new BusinessRuleException(NotABackup, ex);
        }
    }

    private string NewBackupPath(string reason)
    {
        var stamp = clock.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var path = Path.Combine(options.BackupFolder, $"inventory-{stamp}-{reason}.db");
        for (var n = 2; File.Exists(path); n++)   // two backups in the same second
            path = Path.Combine(options.BackupFolder, $"inventory-{stamp}-{reason}-{n}.db");
        return path;
    }

    /// <summary>The backups, newest first: by when the file was written, then by name (names start with the time).</summary>
    private List<FileInfo> NewestFirst()
    {
        var folder = new DirectoryInfo(options.BackupFolder);
        if (!folder.Exists)
            return [];

        return folder.GetFiles("inventory-*.db")
                     .OrderByDescending(f => f.LastWriteTimeUtc)
                     .ThenByDescending(f => f.Name, StringComparer.Ordinal)
                     .ToList();
    }

    private void DeleteOldBackups()
    {
        foreach (var old in NewestFirst().Skip(options.BackupsToKeep))
            old.Delete();
    }

    private void DeleteTemporaryCopy(string file)
    {
        try
        {
            foreach (var path in new[] { file, file + "-wal", file + "-shm" })
                File.Delete(path);   // no error when the file is not there
        }
        catch (IOException ex)
        {
            log.LogWarning(ex, "Could not delete the temporary copy {File}; Windows will clear it from %TEMP% later", file);
        }
    }

    /// <summary>"daily" from inventory-20261218-101500-daily.db (or …-daily-2.db); "" from a 1.0.0 name, which had no reason.</summary>
    private static string ReasonOf(string fileName)
    {
        var parts = Path.GetFileNameWithoutExtension(fileName).Split('-');   // inventory, date, time, words…, maybe a number
        return string.Join('-', parts.Skip(3).Where(part => !part.All(char.IsAsciiDigit)));
    }

    private static string ConnectionString(string path, SqliteOpenMode mode)
        => new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString();
}
