using TimeLog.Services;

namespace TimeLog.Tests.Fakes;

/// <summary>Answers yes/no questions for the user and remembers what was asked.</summary>
public sealed class FakeDialogService : IDialogService
{
    public bool Answer { get; set; } = true;

    public List<string> Questions { get; } = [];

    public bool Confirm(string message, string title)
    {
        Questions.Add(message);
        return Answer;
    }
}
