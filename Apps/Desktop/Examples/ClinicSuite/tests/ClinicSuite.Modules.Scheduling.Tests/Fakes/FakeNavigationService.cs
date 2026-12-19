using ClinicSuite.Shared.UI.Navigation;

namespace ClinicSuite.Modules.Scheduling.Tests.Fakes;

/// <summary>Remembers where a ViewModel asked to go, instead of going there.</summary>
public sealed class FakeNavigationService : INavigationService
{
    public object? Current => null;

    public event EventHandler? CurrentChanged { add { } remove { } }

    public string? LastRoute { get; private set; }

    public object? LastParameter { get; private set; }

    public Task NavigateAsync(string route, object? parameter = null)
    {
        LastRoute = route;
        LastParameter = parameter;
        return Task.CompletedTask;
    }
}
