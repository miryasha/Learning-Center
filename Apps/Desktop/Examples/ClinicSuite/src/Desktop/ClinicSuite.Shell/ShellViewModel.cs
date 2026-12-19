using ClinicSuite.ApiClient;
using ClinicSuite.Shared.UI;
using ClinicSuite.Shared.UI.Messages;
using ClinicSuite.Shared.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ClinicSuite.Shell;

/// <summary>The main window's controller: the menu built from the modules, the page on screen, sign-in state, status.</summary>
public partial class ShellViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly ISessionApi _session;
    private readonly IReadOnlyList<IClinicModule> _modules;

    public ShellViewModel(INavigationService navigation, ISessionApi session, IReadOnlyList<IClinicModule> modules)
    {
        _navigation = navigation;
        _session = session;
        _modules = modules;
        Menu = modules.Select(m => new MenuItemViewModel(m.Title, new AsyncRelayCommand(() => navigation.NavigateAsync(m.StartRoute)))).ToList();
        navigation.CurrentChanged += (_, _) => CurrentPage = navigation.Current;

        // Modules announce what they did; the Shell shows it. Neither knows the other (module 07, messaging).
        WeakReferenceMessenger.Default.Register<ShellViewModel, StatusMessage>(this, static (shell, message) => shell.Status = message.Text);
    }

    public string Title { get; } = $"ClinicSuite {ShellVersion.Current}";

    public IReadOnlyList<MenuItemViewModel> Menu { get; }

    [ObservableProperty]
    private object? _currentPage;

    [ObservableProperty]
    private string _signedInAs = "Connecting...";

    [ObservableProperty]
    private string _status = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasServerProblem))]
    private string? _serverProblem;

    public bool HasServerProblem => !string.IsNullOrEmpty(ServerProblem);

    /// <summary>Asks the server who we are (this also proves it can be reached), then opens the first module.</summary>
    [RelayCommand]
    private async Task StartAsync(CancellationToken ct)
    {
        ServerProblem = null;
        SignedInAs = "Connecting...";
        try
        {
            var me = await _session.GetCurrentUserAsync(ct);
            // "CONTOSO\\ana" shows as "ana": the person, not the domain or the computer.
            SignedInAs = $"Signed in as {me.Name[(me.Name.LastIndexOf('\\') + 1)..]}";
            Status = $"Connected. Server version {me.ServerVersion}.";
            if (CurrentPage is null && _modules.Count > 0)
            {
                await _navigation.NavigateAsync(_modules[0].StartRoute);
            }
        }
        catch (ApiException ex)
        {
            SignedInAs = "Not connected";
            ServerProblem = ex.Message;
        }
    }
}
