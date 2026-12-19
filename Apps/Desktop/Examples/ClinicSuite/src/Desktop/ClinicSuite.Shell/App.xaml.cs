using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using ClinicSuite.ApiClient;
using ClinicSuite.Modules.Billing;
using ClinicSuite.Modules.Patients;
using ClinicSuite.Modules.Scheduling;
using ClinicSuite.Shared.UI;
using ClinicSuite.Shared.UI.Dialogs;
using ClinicSuite.Shared.UI.Navigation;
using ClinicSuite.Shell.Navigation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;

namespace ClinicSuite.Shell;

/// <summary>
/// The composition root: registers each module, the API client and the Shell, merges each module's Views, hooks the
/// crash handlers and opens the main window. A new module is one more entry in <see cref="Modules"/>.
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    /// <summary>Every module the Shell hosts, in menu order.</summary>
    public static IClinicModule[] Modules() => [new PatientsModule(), new SchedulingModule(), new BillingModule()];

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        UseWindowsRegionalSettings();

        var paths = ShellPaths.Resolve(e.Args);
        _host = BuildHost(e.Args, paths);
        var logger = _host.Services.GetRequiredService<ILogger<App>>();
        HookCrashHandlers(logger);
        _host.Start();
        logger.LogInformation("ClinicSuite {Version} starting. Server: {Api}", ShellVersion.Current, _host.Services.GetRequiredService<ApiAddress>().BaseUrl.AbsoluteUri);

        // Each module brings a ResourceDictionary of DataTemplates (ViewModel to View); merge them so pages can show.
        foreach (var module in _host.Services.GetRequiredService<IReadOnlyList<IClinicModule>>())
        {
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = module.Views });
        }

        var window = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
        _host.Services.GetRequiredService<ShellViewModel>().StartCommand.Execute(null);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();   // disposes the services, and flushes and closes the log file
        base.OnExit(e);
    }

    /// <summary>Builds the host with every registration. Public and static so a test can check every screen resolves.</summary>
    public static IHost BuildHost(string[] args, ShellPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,   // where appsettings.json is copied
        });

        // Fail at startup, not on the first click, if a registration is missing.
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        }));

        // The server's address: appsettings.json, or --Api:BaseUrl http://server:5080/ on the command line.
        var api = ApiAddress.From(builder.Configuration);
        var filesToKeep = builder.Configuration.GetValue("Logging:FilesToKeep", 14);

        builder.Services.AddSerilog(log => log
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System.Net.Http", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                Path.Combine(paths.LogsFolder, "clinicsuite-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: filesToKeep,
                formatProvider: CultureInfo.InvariantCulture));

        builder.Services.AddSingleton(paths);
        builder.Services.AddSingleton(api);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddClinicApiClient(api.BaseUrl);

        // Shared.UI services, one each.
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<INavigationService, NavigationService>();

        // The modules: the Shell only knows IClinicModule. Each registers its own ViewModels and routes.
        var modules = Modules();
        builder.Services.AddSingleton<IReadOnlyList<IClinicModule>>(modules);
        foreach (var module in modules)
        {
            module.Register(builder.Services);
        }

        builder.Services.AddSingleton<ShellViewModel>();
        builder.Services.AddTransient<MainWindow>();
        return builder.Build();
    }

    /// <summary>The three places an unexpected exception can surface. Log every one; never close silently.</summary>
    private void HookCrashHandlers(ILogger<App> logger)
    {
        DispatcherUnhandledException += (_, e) =>
        {
            logger.LogError(e.Exception, "Unhandled exception on the UI thread");
            MessageBox.Show("Something went wrong. The details are in the log.", "ClinicSuite", MessageBoxButton.OK, MessageBoxImage.Warning);
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            logger.LogCritical(e.ExceptionObject as Exception, "Unhandled exception; the app will close");
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            logger.LogError(e.Exception, "Unobserved task exception");
            e.SetObserved();
        };
    }

    /// <summary>WPF formats dates and numbers as en-US unless told otherwise. Use the user's Windows settings.</summary>
    private static void UseWindowsRegionalSettings()
        => FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));
}
