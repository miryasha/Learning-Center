using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TimeLog.Data;
using TimeLog.Models;

namespace TimeLog.Services;

/// <summary>
/// Reads and writes the user's own settings: usersettings.json in the data folder (%LocalAppData%\Contoso\TimeLog).
/// A damaged or missing file means default settings, never a crash; a failed save is logged and the user keeps working.
/// </summary>
public sealed class UserSettingsStore(AppPaths paths, ILogger<UserSettingsStore> logger)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public UserSettings Load()
    {
        if (!File.Exists(paths.UserSettingsFile))
            return new UserSettings();
        try
        {
            return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(paths.UserSettingsFile), Options)
                   ?? new UserSettings();
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "The settings file {File} is damaged; using the defaults", paths.UserSettingsFile);
            return new UserSettings();   // a damaged file must never stop the app from starting
        }
    }

    /// <summary>Saves the settings. Returns false (and logs why) if the file could not be written.</summary>
    public bool Save(UserSettings settings)
    {
        var temp = paths.UserSettingsFile + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
            File.Move(temp, paths.UserSettingsFile, overwrite: true);   // never leaves a half-written file
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not save the settings to {File}", paths.UserSettingsFile);
            return false;
        }
    }
}
