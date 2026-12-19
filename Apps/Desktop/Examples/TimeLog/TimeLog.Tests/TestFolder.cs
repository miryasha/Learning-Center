using Microsoft.Data.Sqlite;

namespace TimeLog.Tests;

/// <summary>An empty folder under %TEMP% for one test, deleted afterwards. Never the user's real data folder.</summary>
public sealed class TestFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TimeLog.Tests", Guid.NewGuid().ToString("N"));

    public TestFolder() => Directory.CreateDirectory(Path);

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();   // pooled connections keep database files open
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // Left behind if something still holds a file; it is in %TEMP%.
        }
    }
}
