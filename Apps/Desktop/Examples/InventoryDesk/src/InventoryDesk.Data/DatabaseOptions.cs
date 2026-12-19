namespace InventoryDesk.Data;

/// <summary>Where the database file and its backups live. The App decides the folder; Data only uses it.</summary>
/// <param name="DatabasePath">Full path of the SQLite file, for example %LocalAppData%\Contoso\InventoryDesk\inventory.db.</param>
/// <param name="BackupFolder">Where backups are written, for example %LocalAppData%\Contoso\InventoryDesk\backups.</param>
/// <param name="BackupsToKeep">Older backups beyond this number are deleted after each new one.</param>
public sealed record DatabaseOptions(string DatabasePath, string BackupFolder, int BackupsToKeep = 10)
{
    /// <summary>The connection string for the file. Built with the builder so a path with ; or = cannot break it.</summary>
    public string ConnectionString => new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = DatabasePath }.ToString();
}
