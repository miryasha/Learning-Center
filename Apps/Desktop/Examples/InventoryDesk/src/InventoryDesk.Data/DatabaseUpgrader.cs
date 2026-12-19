using InventoryDesk.Core.Backups;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryDesk.Data;

/// <summary>What the upgrade did: the migrations it applied and the backup it made first (null when none was needed).</summary>
public sealed record UpgradeResult(IReadOnlyList<string> AppliedMigrations, string? BackupPath);

/// <summary>
/// Brings the database up to date at startup, safely: if migrations are pending, back the data up first
/// (reason before-migration), then migrate. A new install has no data yet, so it just gets its database.
/// </summary>
public sealed class DatabaseUpgrader(
    IDbContextFactory<AppDbContext> factory,
    IBackupService backups,
    DatabaseOptions options,
    ILogger<DatabaseUpgrader> log)
{
    public async Task<UpgradeResult> UpgradeAsync(CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(options.DatabasePath)!);
        await using var db = await factory.CreateDbContextAsync(ct);

        var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
        if (pending.Count == 0)
        {
            log.LogInformation("Database is up to date");
            return new UpgradeResult([], null);
        }

        // null on a new install: there is nothing to back up yet (module 13).
        var backup = await backups.BackUpNowAsync(BackupReasons.BeforeMigration, ct);
        if (backup is not null)
            log.LogInformation("Backed up the database to {Backup} before {Count} migration(s)", backup, pending.Count);

        // Never EnsureCreated() in an app that uses migrations: it skips the migration history.
        await db.Database.MigrateAsync(ct);   // creates the file if it does not exist
        log.LogInformation("Applied migrations: {Migrations}", string.Join(", ", pending));
        return new UpgradeResult(pending, backup);
    }
}
