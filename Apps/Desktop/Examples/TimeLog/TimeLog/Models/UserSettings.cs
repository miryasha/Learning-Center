namespace TimeLog.Models;

/// <summary>
/// The user's own preferences, saved by the app while they work (usersettings.json in the data folder).
/// Settings that ship with the app are in appsettings.json instead (see TimeLogOptions).
/// </summary>
public sealed record UserSettings
{
    public const string LightTheme = "Light";
    public const string DarkTheme = "Dark";

    /// <summary><see cref="LightTheme"/> or <see cref="DarkTheme"/>.</summary>
    public string Theme { get; init; } = LightTheme;

    /// <summary>The project the timer was last started on, chosen again at the next start.</summary>
    public int? LastProjectId { get; init; }
}
