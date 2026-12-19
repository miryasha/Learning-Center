using InventoryDesk.Core.Backups;

namespace InventoryDesk.Tests.Fakes;

/// <summary>Backups as a list. Remembers what was asked, and does what the test says (return a path, or fail).</summary>
public sealed class FakeBackupService : IBackupService
{
    public string BackupFolder { get; set; } = @"C:\Data\backups";

    /// <summary>What ListAsync returns, newest first.</summary>
    public List<BackupFile> Backups { get; } = [];

    /// <summary>The reasons BackUpNowAsync was called with.</summary>
    public List<string> Reasons { get; } = [];

    /// <summary>What the next backup returns: a path, or null for "nothing to back up yet".</summary>
    public string? NextBackup { get; set; } = @"C:\Data\backups\inventory-20260302-093000-manual.db";

    /// <summary>What BackUpIfDueAsync returns: null when no daily backup was due.</summary>
    public string? DueBackup { get; set; }

    /// <summary>When set, every backup and restore throws it.</summary>
    public Exception? Failure { get; set; }

    /// <summary>The files RestoreAsync was asked to restore.</summary>
    public List<string> Restored { get; } = [];

    public Task<string?> BackUpNowAsync(string reason, CancellationToken ct = default)
    {
        Reasons.Add(reason);
        return Failure is null ? Task.FromResult(NextBackup) : Task.FromException<string?>(Failure);
    }

    public Task<string?> BackUpIfDueAsync(CancellationToken ct = default)
        => Failure is null ? Task.FromResult(DueBackup) : Task.FromException<string?>(Failure);

    public Task<IReadOnlyList<BackupFile>> ListAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<BackupFile>>(Backups.ToList());

    public Task<string?> RestoreAsync(string backupFile, CancellationToken ct = default)
    {
        if (Failure is not null)
            return Task.FromException<string?>(Failure);

        Restored.Add(backupFile);
        var safetyCopy = new BackupFile(@"C:\Data\backups\inventory-20260302-100000-before-restore.db",
                                        new DateTime(2026, 3, 2, 10, 0, 0, DateTimeKind.Utc), BackupReasons.BeforeRestore, 4096);
        Backups.Insert(0, safetyCopy);
        return Task.FromResult<string?>(safetyCopy.FilePath);
    }
}
