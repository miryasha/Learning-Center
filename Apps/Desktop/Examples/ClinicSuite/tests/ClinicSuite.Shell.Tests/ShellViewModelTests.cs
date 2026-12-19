using ClinicSuite.ApiClient;
using ClinicSuite.Shared.UI.Messages;
using ClinicSuite.Shared.UI.Navigation;
using ClinicSuite.Shell.Tests.Fakes;
using CommunityToolkit.Mvvm.Messaging;

namespace ClinicSuite.Shell.Tests;

public sealed class ShellViewModelTests
{
    private readonly FakeNavigationService _navigation = new();
    private readonly FakeSessionApi _session = new();

    private ShellViewModel NewViewModel() => new(_navigation, _session, App.Modules());

    [Fact]
    public async Task Start_shows_who_is_signed_in_without_the_domain_and_opens_the_first_module()
    {
        var shell = NewViewModel();

        await shell.StartCommand.ExecuteAsync(null);

        Assert.Equal("Signed in as ana", shell.SignedInAs);
        Assert.False(shell.HasServerProblem);
        Assert.Equal([Routes.PatientSearch], _navigation.Visited);
        Assert.Equal(Routes.PatientSearch, shell.CurrentPage);
    }

    [Fact]
    public async Task When_the_server_cannot_be_reached_it_says_so_and_retry_connects_later()
    {
        _session.FailWith = new ApiException("Cannot reach the ClinicSuite server at http://localhost:5080/.");
        var shell = NewViewModel();

        await shell.StartCommand.ExecuteAsync(null);

        Assert.Equal("Not connected", shell.SignedInAs);
        Assert.True(shell.HasServerProblem);
        Assert.Empty(_navigation.Visited);

        _session.FailWith = null;
        await shell.StartCommand.ExecuteAsync(null);   // the Retry button

        Assert.False(shell.HasServerProblem);
        Assert.Equal("Signed in as ana", shell.SignedInAs);
    }

    [Fact]
    public void The_menu_opens_a_modules_start_screen()
    {
        var shell = NewViewModel();

        shell.Menu.Single(m => m.Title == "Billing").OpenCommand.Execute(null);

        Assert.Equal([Routes.Invoices], _navigation.Visited);
    }

    [Fact]
    public void What_a_module_announces_shows_in_the_status_bar()
    {
        var shell = NewViewModel();
        var text = "Booked Ana Lopez " + Guid.NewGuid().ToString("N");

        WeakReferenceMessenger.Default.Send(new StatusMessage(text));

        Assert.Equal(text, shell.Status);
        GC.KeepAlive(shell);
    }
}
