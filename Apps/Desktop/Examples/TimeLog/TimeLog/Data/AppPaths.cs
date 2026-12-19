using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace TimeLog.Data;

/// <summary>
/// One place that knows the folders: %LocalAppData%\Contoso\TimeLog\timelog.db, …\logs\, …\backups\ and
/// …\usersettings.json. Never next to the exe: Program Files is read-only for normal users, and an update replaces the
/// app's folder.
/// </summary>
public sealed record AppPaths(string DataFolder)
{
    /// <summary>Set this environment variable (or pass --data-dir) to use another folder, for example in tests.</summary>
    public const string DataFolderVariable = "TIMELOG_DATA_DIR";

    /// <summary>%LocalAppData%\Contoso\TimeLog: per user, on this PC, writable without admin rights.</summary>
    public static string DefaultDataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Contoso", "TimeLog");

    public string DatabaseFile => Path.Combine(DataFolder, "timelog.db");

    public string LogsFolder => Path.Combine(DataFolder, "logs");

    public string BackupsFolder => Path.Combine(DataFolder, "backups");

    public string UserSettingsFile => Path.Combine(DataFolder, "usersettings.json");

    /// <summary>
    /// The name of the single-instance mutex. Local\ means one per signed-in Windows user. Two copies may run only with
    /// different data folders (a test, a demo), so another folder gets its own name.
    /// </summary>
    public string SingleInstanceName
    {
        get
        {
            const string Name = @"Local\Contoso.TimeLog";
            if (string.Equals(DataFolder, Path.GetFullPath(DefaultDataFolder), StringComparison.OrdinalIgnoreCase))
                return Name;
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(DataFolder.ToUpperInvariant()));
            return Name + "." + Convert.ToHexString(hash)[..16];
        }
    }

    /// <summary>--data-dir "folder" first, then TIMELOG_DATA_DIR, then %LocalAppData%\Contoso\TimeLog. Creates the folder.</summary>
    public static AppPaths Resolve(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        string? folder = null;
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], "--data-dir", StringComparison.OrdinalIgnoreCase))
                folder = args[i + 1];
        }

        folder ??= Environment.GetEnvironmentVariable(DataFolderVariable);
        if (string.IsNullOrWhiteSpace(folder))
            folder = DefaultDataFolder;

        var paths = new AppPaths(Path.GetFullPath(folder));
        Directory.CreateDirectory(paths.DataFolder);
        return paths;
    }
}
