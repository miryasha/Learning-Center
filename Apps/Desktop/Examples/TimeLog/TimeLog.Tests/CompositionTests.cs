using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TimeLog.Data;
using TimeLog.Services;
using TimeLog.ViewModels;

namespace TimeLog.Tests;

/// <summary>
/// Builds the app's real container (App.BuildHost, with ValidateOnBuild) and asks it for every screen. Catches a
/// forgotten registration in the test run, instead of when a user clicks the button that opens that screen.
/// </summary>
public sealed class CompositionTests : IDisposable
{
    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Every_screen_and_service_can_be_created_from_the_container()
    {
        using var host = App.BuildHost([], new AppPaths(_folder.Path));

        Assert.NotNull(host.Services.GetRequiredService<MainViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<DatabaseUpgrader>());
        var report = host.Services.GetRequiredService<ReportViewModel>();
        Assert.Equal(new[] { "CSV", "JSON" }, report.Exporters.Select(e => e.Format));
        Assert.Same(host.Services.GetRequiredService<IDialogService>(), host.Services.GetRequiredService<IFileDialogService>());
    }

    [Fact]
    public void The_shipped_settings_come_from_appsettings_json()
    {
        using var host = App.BuildHost([], new AppPaths(_folder.Path));

        var options = host.Services.GetRequiredService<IOptions<TimeLogOptions>>().Value;

        Assert.Equal(5, options.RoundToMinutes);
        Assert.Equal("", options.UpdateSource);
    }

    [Fact]
    public async Task A_wrong_setting_stops_the_app_at_start_with_a_clear_message()
    {
        using var host = App.BuildHost(["--TimeLog:RoundToMinutes", "0"], new AppPaths(_folder.Path));

        var refused = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains("TimeLog:RoundToMinutes must be between 1 and 60.", refused.Message, StringComparison.Ordinal);
    }
}
