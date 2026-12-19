using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace TimeLog.Data;

/// <summary>What the upgrade did: the migrations it applied and the backup it made first (null when none was needed).</summary>
public sealed record UpgradeResult(IReadOnlyList<string> AppliedMigrations, string? BackupPath);

/// <summary>
/// Brings the database up to date at startup, safely. Each user has their own SQLite file, so the app applies the
/// migrations itself: if the file already holds data and migrations are pending, back it up first, then migrate.
/// Then make sure the database is in WAL mode.
/// </summary>
public sealed class DatabaseUpgrader(
    IDbContextFactory<TimeLogDbContext> factory,
    BackupService backups,
    AppPaths paths,
    ILogger<DatabaseUpgrader> logger)
{
    public async Task<UpgradeResult> UpgradeAsync()
    {
        var hadData = File.Exists(paths.DatabaseFile) && new FileInfo(paths.DatabaseFile).Length > 0;   // before EF opens it
        await using var db = await factory.CreateDbContextAsync();

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        string? backup = null;
        if (pending.Count > 0)
        {
            if (hadData)
            {
                backup = backups.BackUpBeforeUpgrade();
                logger.LogInformation("Backed up the database to {Backup} before {Count} migration(s)", backup, pending.Count);
            }

            // Never EnsureCreated() in an app that uses migrations: it skips the migration history.
            await db.Database.MigrateAsync();
            logger.LogInformation("Applied migrations: {Migrations}", pending);
        }
        else
        {
            logger.LogInformation("Database is up to date");
        }

        await UseWriteAheadLogAsync(db);
        return new UpgradeResult(pending, backup);
    }

    /// <summary>
    /// WAL mode (write-ahead logging) lets reads continue while a write happens. The setting is stored in the file.
    /// EF Core already creates new SQLite files in WAL mode; this check covers an older file, or a backup copied back
    /// by hand (VACUUM INTO copies are not in WAL mode), and changes it once. After that it just reads "wal".
    /// </summary>
    private async Task UseWriteAheadLogAsync(TimeLogDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA journal_mode;";
            var mode = (string?)await command.ExecuteScalarAsync();
            if (string.Equals(mode, "wal", StringComparison.OrdinalIgnoreCase))
                return;

            command.CommandText = "PRAGMA journal_mode=WAL;";
            await command.ExecuteScalarAsync();
            logger.LogInformation("Switched the database from {Mode} to WAL mode", mode);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
