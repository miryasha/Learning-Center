namespace InventoryDesk.Core.Backups;

/// <summary>One backup in the backup folder, as the restore screen lists it.</summary>
/// <param name="FilePath">The full path of the copy.</param>
/// <param name="WrittenUtc">When the copy was made, in UTC. The screen shows local time.</param>
/// <param name="Reason">Why it was made (a <see cref="BackupReasons"/> value), or "" for a copy from version 1.0.0.</param>
/// <param name="Bytes">The file's size.</param>
public sealed record BackupFile(string FilePath, DateTime WrittenUtc, string Reason, long Bytes);
