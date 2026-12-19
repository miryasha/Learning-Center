namespace InventoryDesk.Core.Backups;

/// <summary>Why a backup was made. It ends the file name: inventory-20261218-101500-daily.db.</summary>
public static class BackupReasons
{
    /// <summary>The user pressed Back up now.</summary>
    public const string Manual = "manual";

    /// <summary>At start-up, because the newest backup was more than a day old.</summary>
    public const string Daily = "daily";

    /// <summary>Just before the database was upgraded to a new version (migrations).</summary>
    public const string BeforeMigration = "before-migration";

    /// <summary>The data as it was just before a restore replaced it: restore this copy to undo the restore.</summary>
    public const string BeforeRestore = "before-restore";
}
