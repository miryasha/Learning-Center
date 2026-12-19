using ClinicSuite.Shared.UI.Navigation;

namespace ClinicSuite.Shell.Tests.Fakes;

/// <summary>Navigation that only remembers the route, and shows the route's name as the "page".</summary>
public sealed class FakeNavigationService : INavigationService
{
    public object? Current { get; private set; }

    public event EventHandler? CurrentChanged;

    public List<string> Visited { get; } = [];

    public Task NavigateAsync(string route, object? parameter = null)
    {
        Visited.Add(route);
        Current = route;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }
}
