using System.IO;

namespace ClinicSuite.Shell;

/// <summary>
/// Where the desktop keeps its own files: only logs. The data lives on the server. %LocalAppData%\Contoso\ClinicSuite,
/// unless --data-dir or CLINICSUITE_DATA_DIR names another folder (the UI tests use a temporary one).
/// </summary>
public sealed record ShellPaths(string Root)
{
    public string LogsFolder => Path.Combine(Root, "logs");

    public static ShellPaths Resolve(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var index = Array.IndexOf(args, "--data-dir");
        var root = index >= 0 && index + 1 < args.Length
            ? args[index + 1]
            : Environment.GetEnvironmentVariable("CLINICSUITE_DATA_DIR");
        if (string.IsNullOrWhiteSpace(root))
        {
            root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Contoso", "ClinicSuite");
        }
        var paths = new ShellPaths(Path.GetFullPath(root));
        Directory.CreateDirectory(paths.LogsFolder);
        return paths;
    }
}
