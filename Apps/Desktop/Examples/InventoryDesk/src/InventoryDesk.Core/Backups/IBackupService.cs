namespace InventoryDesk.Core.Backups;

/// <summary>
/// Copies the database to the backups folder, and back. Declared in Core so the screens can offer "Back up now" and
/// "Restore from backup" without knowing about SQLite; implemented in the Data project.
/// </summary>
public interface IBackupService
{
    /// <summary>The folder the copies go to, to show the user.</summary>
    string BackupFolder { get; }

    /// <summary>
    /// Makes a consistent copy while the app keeps running, named with the time (UTC) and <paramref name="reason"/>
    /// (one of <see cref="BackupReasons"/>), keeps only the newest copies, and returns the new file's path.
    /// Returns <c>null</c> when there is no data to back up yet (the first start).
    /// </summary>
    Task<string?> BackUpNowAsync(string reason, CancellationToken ct = default);

    /// <summary>
    /// Backs up (reason <see cref="BackupReasons.Daily"/>) when there is no backup yet or the newest is more than a day
    /// old. Returns the new file's path, or <c>null</c> when none was due.
    /// </summary>
    Task<string?> BackUpIfDueAsync(CancellationToken ct = default);

    /// <summary>The backups in the backup folder, newest first.</summary>
    Task<IReadOnlyList<BackupFile>> ListAsync(CancellationToken ct = default);

    /// <summary>
    /// Replaces all the current data with the copy in <paramref name="backupFile"/>. First checks that the file is a
    /// healthy InventoryDesk database; then backs up the current data (reason <see cref="BackupReasons.BeforeRestore"/>),
    /// so the restore can be undone; then copies the backup in and brings it up to the current version.
    /// Returns the path of the before-restore copy.
    /// Throws <see cref="Common.BusinessRuleException"/> when the file cannot be used; nothing is changed then.
    /// </summary>
    Task<string?> RestoreAsync(string backupFile, CancellationToken ct = default);
}
