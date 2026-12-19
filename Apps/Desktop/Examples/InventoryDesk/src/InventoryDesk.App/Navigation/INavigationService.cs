namespace InventoryDesk.App.Navigation;

/// <summary>
/// Changes the page shown in the main window. ViewModels ask this; they never create Views, so they stay testable.
/// </summary>
public interface INavigationService
{
    /// <summary>Shows the page for <typeparamref name="TViewModel"/> and returns that ViewModel, so the caller can load it.</summary>
    TViewModel NavigateTo<TViewModel>() where TViewModel : class;
}
