namespace ClinicSuite.Shared.UI.Dialogs;

/// <summary>Message boxes, behind an interface: ViewModels never call MessageBox, so their tests can answer for the user.</summary>
public interface IDialogService
{
    /// <summary>Asks a yes/no question; true for yes.</summary>
    bool Confirm(string title, string message);
}
