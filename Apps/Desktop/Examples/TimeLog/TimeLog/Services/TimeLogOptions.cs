namespace TimeLog.Services;

/// <summary>
/// Settings that ship with the app, the same for every user: the "TimeLog" section of appsettings.json.
/// Read through IOptions&lt;TimeLogOptions&gt;. The user's own preferences live in usersettings.json instead.
/// </summary>
public sealed class TimeLogOptions
{
    public const string Section = "TimeLog";

    /// <summary>Start and end times round to the nearest this many minutes (1 to 60).</summary>
    public int RoundToMinutes { get; set; } = 5;

    /// <summary>How many daily log files to keep.</summary>
    public int LogFilesToKeep { get; set; } = 14;

    /// <summary>Where Velopack looks for new versions: a web address or a folder. Empty: updates are not set up.</summary>
    public string UpdateSource { get; set; } = "";
}
