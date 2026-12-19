using TimeLog.Services;

namespace TimeLog.Tests.Fakes;

/// <summary>Remembers the folders opened, instead of starting File Explorer.</summary>
public sealed class FakeFolderOpener : IFolderOpener
{
    public List<string> Opened { get; } = [];

    public void Open(string folder) => Opened.Add(folder);
}
