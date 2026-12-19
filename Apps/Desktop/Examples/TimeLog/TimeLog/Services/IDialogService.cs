namespace TimeLog.Services;

/// <summary>
/// Message boxes, behind an interface. ViewModels use this instead of MessageBox, so a test can answer for the user.
/// Kept small on purpose (interface segregation): file dialogs are a separate interface, IFileDialogService.
/// </summary>
public interface IDialogService
{
    /// <summary>Asks a yes/no question. True when the user chose Yes.</summary>
    bool Confirm(string message, string title);
}
