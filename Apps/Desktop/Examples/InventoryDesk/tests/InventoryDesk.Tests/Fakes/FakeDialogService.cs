using InventoryDesk.App.Services;

namespace InventoryDesk.Tests.Fakes;

/// <summary>Answers dialogs for the user and remembers what was asked.</summary>
public sealed class FakeDialogService : IDialogService
{
    /// <summary>What the "user" answers to every Confirm.</summary>
    public bool Answer { get; set; } = true;

    public List<string> Questions { get; } = [];

    public bool Confirm(string message, string title)
    {
        Questions.Add(message);
        return Answer;
    }
}
