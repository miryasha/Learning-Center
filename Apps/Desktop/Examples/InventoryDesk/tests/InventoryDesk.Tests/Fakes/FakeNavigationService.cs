using InventoryDesk.App.Navigation;

namespace InventoryDesk.Tests.Fakes;

/// <summary>Creates pages from factories the test registers, and remembers which page is "on screen".</summary>
public sealed class FakeNavigationService : INavigationService
{
    private readonly Dictionary<Type, Func<object>> _pages = [];

    /// <summary>The page last navigated to, or null if nothing navigated.</summary>
    public object? Current { get; private set; }

    public void Register<TViewModel>(Func<TViewModel> create) where TViewModel : class
        => _pages[typeof(TViewModel)] = create;

    public TViewModel NavigateTo<TViewModel>() where TViewModel : class
    {
        var page = (TViewModel)_pages[typeof(TViewModel)]();
        Current = page;
        return page;
    }
}
