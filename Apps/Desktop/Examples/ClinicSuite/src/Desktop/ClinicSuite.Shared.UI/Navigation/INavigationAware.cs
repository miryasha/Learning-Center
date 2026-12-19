namespace ClinicSuite.Shared.UI.Navigation;

/// <summary>A ViewModel that loads something when it is shown, for example the patient whose id it was given.</summary>
public interface INavigationAware
{
    Task OnNavigatedToAsync(object? parameter);
}
