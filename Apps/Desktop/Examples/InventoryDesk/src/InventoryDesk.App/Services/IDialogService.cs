namespace InventoryDesk.App.Services;

/// <summary>
/// Message boxes, behind an interface. ViewModels use this instead of MessageBox, so a test can answer for the user
/// (see FakeDialogService in the tests). UI-only: business rules never go here.
/// </summary>
public interface IDialogService
{
    /// <summary>Asks a yes/no question. True when the user chose Yes.</summary>
    bool Confirm(string message, string title);
}
