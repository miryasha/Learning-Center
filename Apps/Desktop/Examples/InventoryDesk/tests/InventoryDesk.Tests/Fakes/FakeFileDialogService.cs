using InventoryDesk.App.Services;

namespace InventoryDesk.Tests.Fakes;

/// <summary>Picks a file for the user: whatever the test sets (null means the user pressed Cancel).</summary>
public sealed class FakeFileDialogService : IFileDialogService
{
    public string? FileToPick { get; set; }

    public string? AskedFilter { get; private set; }

    public string? AskOpenFile(string filter)
    {
        AskedFilter = filter;
        return FileToPick;
    }
}
