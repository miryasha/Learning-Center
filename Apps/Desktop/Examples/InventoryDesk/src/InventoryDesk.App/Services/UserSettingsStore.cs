using System.IO;
using System.Text.Json;

namespace InventoryDesk.App.Services;

/// <summary>
/// What the user chose last time, kept for next time. Not shipped settings (those are appsettings.json, read through
/// IOptions&lt;InventoryOptions&gt;): the app writes these while the user works.
/// </summary>
public sealed record UserSettings
{
    /// <summary>The product list's Low stock only filter.</summary>
    public bool LowStockOnly { get; init; }
}

/// <summary>Reads and writes usersettings.json in the data folder (%LocalAppData%\Contoso\InventoryDesk).</summary>
public sealed class UserSettingsStore(AppPaths paths)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public UserSettings Load()
    {
        if (!File.Exists(paths.UserSettingsFile)) return new UserSettings();
        try
        {
            return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(paths.UserSettingsFile), Options)
                   ?? new UserSettings();
        }
        catch (JsonException)
        {
            return new UserSettings();   // a damaged file must never stop the app from starting
        }
    }

    public void Save(UserSettings settings)
    {
        var temp = paths.UserSettingsFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, paths.UserSettingsFile, overwrite: true);   // never leaves a half-written file
    }
}
