using System.Reflection;
using ClinicSuite.Shared.UI;
using ClinicSuite.Shared.UI.Navigation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ClinicSuite.Shell.Tests;

/// <summary>
/// The composition root, checked without opening a window: a missing registration or a route nobody registered fails
/// here, named, instead of on the first click in front of a user.
/// </summary>
public sealed class CompositionTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ClinicSuite.Shell.Tests", Guid.NewGuid().ToString("N"));
    private readonly IHost _host;

    public CompositionTests()
    {
        Directory.CreateDirectory(_folder);
        // ValidateOnBuild is on, so Build() itself fails if any constructor asks for something not registered.
        _host = App.BuildHost(["--Api:BaseUrl", "http://localhost:5080/"], new ShellPaths(_folder));
    }

    public void Dispose()
    {
        _host.Dispose();   // closes the log file, so the folder can go
        Directory.Delete(_folder, recursive: true);
    }

    public static TheoryData<string> AllRoutes()
    {
        var data = new TheoryData<string>();
        foreach (var field in typeof(Routes).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral))
        {
            data.Add((string)field.GetRawConstantValue()!);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(AllRoutes))]
    public void Every_route_has_exactly_one_screen_and_it_can_be_created(string route)
    {
        var registered = _host.Services.GetServices<PageRoute>().Where(r => r.Route == route).ToList();

        var page = Assert.Single(registered);
        Assert.NotNull(_host.Services.GetRequiredService(page.ViewModelType));
    }

    [Fact]
    public void Every_module_is_on_the_menu_and_starts_on_a_registered_route()
    {
        var modules = _host.Services.GetRequiredService<IReadOnlyList<IClinicModule>>();
        var shell = _host.Services.GetRequiredService<ShellViewModel>();
        var routes = _host.Services.GetServices<PageRoute>().Select(r => r.Route).ToHashSet();

        Assert.Equal(["Patients", "Scheduling", "Billing"], shell.Menu.Select(m => m.Title));
        Assert.All(modules, m => Assert.Contains(m.StartRoute, routes));
        Assert.Equal(["MenuPatients", "MenuScheduling", "MenuBilling"], shell.Menu.Select(m => m.AutomationId));
    }

    [Fact]
    public void The_address_given_on_the_command_line_wins_over_appsettings()
    {
        Assert.Equal(new Uri("http://localhost:5080/"), _host.Services.GetRequiredService<ApiAddress>().BaseUrl);
    }
}
