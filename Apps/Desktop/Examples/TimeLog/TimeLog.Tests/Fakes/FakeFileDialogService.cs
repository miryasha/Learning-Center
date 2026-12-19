using TimeLog.Services;

namespace TimeLog.Tests.Fakes;

/// <summary>Answers the Save As dialog for the user and remembers the name that was suggested.</summary>
public sealed class FakeFileDialogService : IFileDialogService
{
    /// <summary>The path the "user" picks. Null: the user cancels.</summary>
    public string? Answer { get; set; }

    public List<string> Suggested { get; } = [];

    public string? AskSaveFile(string defaultName)
    {
        Suggested.Add(defaultName);
        return Answer;
    }
}
