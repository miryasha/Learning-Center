using InventoryDesk.App.Services;
using Microsoft.Data.Sqlite;

namespace InventoryDesk.Tests;

/// <summary>
/// An empty folder under %TEMP% for one test, deleted afterwards. Tests that need files use this, so they never touch
/// the real data in %LocalAppData%\Contoso\InventoryDesk.
/// </summary>
public sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "InventoryDesk.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
        AppPaths = new AppPaths(Path);
    }

    public string Path { get; }

    /// <summary>The app's file layout (inventory.db, usersettings.json, logs, backups) inside this folder.</summary>
    public AppPaths AppPaths { get; }

    /// <summary>The full path of <paramref name="name"/> in this folder.</summary>
    public string File(string name) => System.IO.Path.Combine(Path, name);

    /// <summary>Writes the lines to a new file in this folder and returns its path.</summary>
    public string WriteLines(string name, params string[] lines)
    {
        var path = File(name);
        System.IO.File.WriteAllLines(path, lines);
        return path;
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();   // pooled connections keep database files open
        if (Directory.Exists(Path))
            Directory.Delete(Path, recursive: true);
    }
}
