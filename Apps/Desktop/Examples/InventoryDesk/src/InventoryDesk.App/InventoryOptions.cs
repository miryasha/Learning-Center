namespace InventoryDesk.App;

/// <summary>
/// Shipped settings: the "Inventory" section of appsettings.json, next to the exe. Developers change them through a
/// release; read them through IOptions&lt;InventoryOptions&gt;. The user's own choices are in UserSettingsStore instead.
/// </summary>
public sealed class InventoryOptions
{
    /// <summary>Older backups beyond this number are deleted after each new one.</summary>
    public int BackupsToKeep { get; set; } = 10;

    /// <summary>One log file per day; older ones beyond this number are deleted.</summary>
    public int LogFilesToKeep { get; set; } = 14;
}
