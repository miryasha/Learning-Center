namespace TimeLog.Services;

/// <summary>The Save As dialog, behind an interface so ViewModels stay testable. Only the screens that save files use it.</summary>
public interface IFileDialogService
{
    /// <summary>Asks where to save a file, suggesting <paramref name="defaultName"/>. Null if the user cancels.</summary>
    string? AskSaveFile(string defaultName);
}
