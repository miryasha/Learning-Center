using System.Diagnostics;
using System.IO;

namespace TimeLog.Services;

/// <summary>Opens a folder in File Explorer, creating it first if needed.</summary>
public sealed class FolderOpener : IFolderOpener
{
    public void Open(string folder)
    {
        Directory.CreateDirectory(folder);
        using var explorer = Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { folder } });
    }
}
