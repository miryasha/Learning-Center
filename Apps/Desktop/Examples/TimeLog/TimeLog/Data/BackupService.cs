using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using TimeLog.Services;

namespace TimeLog.Data;

/// <summary>
/// Copies the database with SQLite's VACUUM INTO: one statement that writes a consistent, compact copy of the open
/// database, including changes still in the -wal file. Never File.Copy a database the app may be writing to.
/// Used for "Back up my data…" (a file the user chooses) and before every database upgrade (the backups folder).
/// </summary>
public sealed class BackupService(AppPaths paths) : IBackupService
{
    /// <summary>Upgrade backups beyond this number are deleted, oldest first.</summary>
    public const int UpgradeBackupsToKeep = 5;

    // SQLite's async methods run synchronously, so the copy runs on a background thread to keep the window responsive.
    public Task SaveCopyAsAsync(string targetFile) => Task.Run(() => SaveCopyAs(targetFile));

    /// <summary>Copies the database into the backups folder before an upgrade and returns the copy's path.</summary>
    public string BackUpBeforeUpgrade()
    {
        Directory.CreateDirectory(paths.BackupsFolder);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var target = Path.Combine(paths.BackupsFolder, $"timelog-{stamp}-before-upgrade.db");
        for (var n = 2; File.Exists(target); n++)   // two upgrades in the same second
            target = Path.Combine(paths.BackupsFolder, $"timelog-{stamp}-{n}-before-upgrade.db");
        SaveCopyAs(target);

        // Keep the newest few: newest first, then skip the ones to keep.
        var old = Directory.GetFiles(paths.BackupsFolder, "timelog-*-before-upgrade.db")
                           .OrderByDescending(File.GetLastWriteTimeUtc)
                           .Skip(UpgradeBackupsToKeep);
        foreach (var file in old)
            File.Delete(file);
        return target;
    }

    private void SaveCopyAs(string targetFile)
    {
        var target = Path.GetFullPath(targetFile);
        if (string.Equals(target, Path.GetFullPath(paths.DatabaseFile), StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Choose another file: that one is TimeLog's own database.");

        // VACUUM INTO refuses a file that exists, so write a temporary file, then swap it in.
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temp = target + ".tmp";
        File.Delete(temp);

        // ReadOnly: a missing database throws instead of being created empty. Pooling=False: the files are really closed after.
        var source = new SqliteConnectionStringBuilder
        {
            DataSource = paths.DatabaseFile,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString();
        using (var connection = new SqliteConnection(source))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "VACUUM INTO $target";
            command.Parameters.AddWithValue("$target", temp);
            command.ExecuteNonQuery();
        }

        File.Move(temp, target, overwrite: true);
    }
}
