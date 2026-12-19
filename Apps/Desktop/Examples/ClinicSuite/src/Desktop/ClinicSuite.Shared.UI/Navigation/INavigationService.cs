namespace ClinicSuite.Shared.UI.Navigation;

/// <summary>Moves the Shell to another screen. ViewModels ask for this instead of knowing other ViewModels.</summary>
public interface INavigationService
{
    /// <summary>The ViewModel on screen now, or null before the first navigation.</summary>
    object? Current { get; }

    /// <summary>Raised after <see cref="Current"/> changes.</summary>
    event EventHandler? CurrentChanged;

    /// <summary>Shows the screen registered for the route, and gives it the parameter (for example a patient id).</summary>
    Task NavigateAsync(string route, object? parameter = null);
}
