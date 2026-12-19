using ClinicSuite.Shared.UI.Dialogs;

namespace ClinicSuite.Modules.Scheduling.Tests.Fakes;

/// <summary>Answers the question for the user, and remembers that it was asked.</summary>
public sealed class FakeDialogService : IDialogService
{
    public bool Answer { get; set; } = true;

    public string? LastQuestion { get; private set; }

    public bool Confirm(string title, string message)
    {
        LastQuestion = message;
        return Answer;
    }
}
