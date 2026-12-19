namespace TimeLog.Services;

/// <summary>"Back up my data": a copy of the database the user can keep somewhere safe. Implemented in Data/BackupService.</summary>
public interface IBackupService
{
    /// <summary>
    /// Writes a consistent, compact copy of the database to <paramref name="targetFile"/>, replacing it, while the app keeps
    /// running. Throws IOException if the file cannot be written.
    /// </summary>
    Task SaveCopyAsAsync(string targetFile);
}
