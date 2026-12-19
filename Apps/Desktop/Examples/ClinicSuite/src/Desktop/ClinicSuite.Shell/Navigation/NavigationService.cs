using ClinicSuite.Shared.UI.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSuite.Shell.Navigation;

/// <summary>
/// Finds the ViewModel registered for a route, makes a new one, shows it, then hands it the parameter.
/// This is one of the few classes allowed to use IServiceProvider directly (module 04): its job is to create pages.
/// </summary>
public sealed class NavigationService(IServiceProvider services, IEnumerable<PageRoute> routes) : INavigationService
{
    private readonly Dictionary<string, Type> _routes = routes.ToDictionary(r => r.Route, r => r.ViewModelType, StringComparer.Ordinal);

    public object? Current { get; private set; }

    public event EventHandler? CurrentChanged;

    public async Task NavigateAsync(string route, object? parameter = null)
    {
        if (!_routes.TryGetValue(route, out var viewModelType))
        {
            throw new InvalidOperationException($"No screen is registered for the route '{route}'. Is its module in App.Modules()?");
        }
        var page = services.GetRequiredService(viewModelType);
        Current = page;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
        if (page is INavigationAware aware)
        {
            await aware.OnNavigatedToAsync(parameter);
        }
    }
}
