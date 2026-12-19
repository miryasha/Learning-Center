namespace TimeLog.Services;

/// <summary>Opens a folder in File Explorer (Help › Open log folder). An interface, so a test can check what was opened.</summary>
public interface IFolderOpener
{
    void Open(string folder);
}
