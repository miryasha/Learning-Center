using System.IO;

namespace InventoryDesk.App.Services;

/// <summary>
/// Where the app keeps its files: the database, user settings, logs and backups, all under one folder per user.
/// Never next to the .exe: Program Files is read-only for normal users, and an update would replace that folder.
/// </summary>
public sealed class AppPaths
{
    /// <summary>Set this environment variable (or pass --data-dir) to use another folder, for example in tests.</summary>
    public const string DataFolderVariable = "INVENTORYDESK_DATA_DIR";

    /// <summary>The normal place: %LocalAppData%\<paramref name="company"/>\<paramref name="product"/>.</summary>
    public AppPaths(string company, string product)
        : this(DefaultRoot(company, product))
    {
    }

    /// <summary>Any folder: a test's temporary folder, or a demo copy (--data-dir).</summary>
    public AppPaths(string root)
    {
        Root = Path.GetFullPath(root);
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(LogsFolder);
    }

    public string Root { get; }

    public string DatabaseFile => Path.Combine(Root, "inventory.db");

    public string UserSettingsFile => Path.Combine(Root, "usersettings.json");

    public string LogsFolder => Path.Combine(Root, "logs");

    public string BackupsFolder => Path.Combine(Root, "backups");

    /// <summary>%LocalAppData%\company\product, without creating it.</summary>
    public static string DefaultRoot(string company, string product)
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), company, product);

    /// <summary>--data-dir "folder" first, then INVENTORYDESK_DATA_DIR, then %LocalAppData%\Contoso\InventoryDesk.</summary>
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
        return string.IsNullOrWhiteSpace(folder) ? new AppPaths("Contoso", "InventoryDesk") : new AppPaths(folder);
    }
}
