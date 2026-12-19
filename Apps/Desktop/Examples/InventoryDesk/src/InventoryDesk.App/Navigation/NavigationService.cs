using InventoryDesk.App.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryDesk.App.Navigation;

/// <summary>
/// Asks the container for a fresh ViewModel and puts it in the shell's CurrentPage.
/// A DataTemplate in MainWindow.xaml tells WPF which View draws each ViewModel.
/// </summary>
public sealed class NavigationService(IServiceProvider services) : INavigationService
{
    public TViewModel NavigateTo<TViewModel>() where TViewModel : class
    {
        var page = services.GetRequiredService<TViewModel>();

        // The shell is fetched here, not taken in the constructor: the shell's own header buttons navigate too, so the
        // shell needs this service, and two constructors that need each other cannot both be built.
        services.GetRequiredService<ShellViewModel>().CurrentPage = page;
        return page;
    }
}
