using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using InventoryDesk.App.Backups;
using InventoryDesk.App.Navigation;
using InventoryDesk.App.Products;
using InventoryDesk.App.Services;
using InventoryDesk.App.Shell;
using InventoryDesk.App.Stock;
using InventoryDesk.Core.Common;
using InventoryDesk.Core.Products;
using InventoryDesk.Core.Stock;
using InventoryDesk.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;

namespace InventoryDesk.App;

/// <summary>
/// The composition root: the one place that knows every class. It makes sure only one copy runs per data folder,
/// builds the host (DI, configuration, logging), hooks the crash handlers, upgrades the database, then opens the main
/// window. This is the only file in the App project that mentions the Data project.
/// </summary>
public partial class App : Application
{
    private static Mutex? _singleInstance;
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        // %LocalAppData%\Contoso\InventoryDesk, unless --data-dir or INVENTORYDESK_DATA_DIR names another folder (tests, demos).
        var paths = AppPaths.Resolve(e.Args);

        _singleInstance = new Mutex(initiallyOwned: true, SingleInstanceName(paths), out bool createdNew);
        if (!createdNew)
        {
            _singleInstance.Dispose();
            _singleInstance = null;   // not ours: nothing to release on exit
            MessageBox.Show("InventoryDesk is already open.", "InventoryDesk");
            Shutdown();
            return;
        }

        base.OnStartup(e);
        UseWindowsRegionalSettings();
        _host = BuildHost(e.Args, paths);

        var logger = _host.Services.GetRequiredService<ILogger<App>>();
        HookCrashHandlers(logger);

        _host.Start();
        logger.LogInformation("InventoryDesk {Version} starting. Data folder: {Folder}", AppVersion.Current, paths.Root);

        if (!UpgradeDatabase(logger, paths))
        {
            Shutdown(1);
            return;
        }

        var window = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
        _host.Services.GetRequiredService<INavigationService>().NavigateTo<ProductListViewModel>().LoadCommand.Execute(null);

        // Once the window is up: a daily backup when the newest is more than a day old (module 13). The status line says so.
        _host.Services.GetRequiredService<ShellViewModel>().BackUpIfDueCommand.Execute(null);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();   // disposes the services and flushes and closes the log file
        _singleInstance?.ReleaseMutex();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    /// <summary>
    /// The name of the mutex that keeps a second copy out. Local\ means one per signed-in Windows user. The data folder
    /// is part of the name: two copies writing one SQLite file cause strange bugs, but a test or demo copy started with
    /// --data-dir may run next to the real one.
    /// </summary>
    public static string SingleInstanceName(AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var folder = SHA256.HashData(Encoding.UTF8.GetBytes(paths.Root.ToUpperInvariant()));
        return @"Local\Contoso.InventoryDesk." + Convert.ToHexString(folder)[..16];
    }

    /// <summary>Builds the host with every registration. Public and static so a test can check every screen resolves.</summary>
    public static IHost BuildHost(string[] args, AppPaths paths)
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

        // Shipped settings from appsettings.json, read through IOptions<InventoryOptions>
        builder.Services.Configure<InventoryOptions>(builder.Configuration.GetSection("Inventory"));

        // Logging: Serilog writes a rolling file per day under the data folder. EF Core's chatter only from warnings up.
        builder.Services.AddSerilog((services, log) => log
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                Path.Combine(paths.LogsFolder, "inventorydesk-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: services.GetRequiredService<IOptions<InventoryOptions>>().Value.LogFilesToKeep,
                formatProvider: CultureInfo.InvariantCulture));

        // Data: the one call into the Data project.
        builder.Services.AddSingleton(paths);
        builder.Services.AddInventoryData(services => new DatabaseOptions(
            paths.DatabaseFile,
            paths.BackupsFolder,
            services.GetRequiredService<IOptions<InventoryOptions>>().Value.BackupsToKeep));

        // Core: rules. Stateless, so one instance each.
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddSingleton<IProductService, ProductService>();
        builder.Services.AddSingleton<IProductImportService, ProductImportService>();
        builder.Services.AddSingleton<IStockService, StockService>();

        // App: UI services, the shell and navigation (one each), and a new ViewModel every time a page opens.
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<IFileDialogService, FileDialogService>();
        builder.Services.AddSingleton<UserSettingsStore>();
        builder.Services.AddSingleton<ShellViewModel>();
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddTransient<ProductListViewModel>();
        builder.Services.AddTransient<ProductEditorViewModel>();
        builder.Services.AddTransient<ProductImportViewModel>();
        builder.Services.AddTransient<StockMovementViewModel>();
        builder.Services.AddTransient<RestoreViewModel>();
        builder.Services.AddTransient<MainWindow>();

        return builder.Build();
    }

    /// <summary>Back up (if needed), then migrate. On failure: log, tell the user where the backup is, and close.</summary>
    private bool UpgradeDatabase(ILogger<App> logger, AppPaths paths)
    {
        var upgrader = _host!.Services.GetRequiredService<DatabaseUpgrader>();
        try
        {
            // No window is open yet, so waiting here is fine. Task.Run keeps the awaits off the UI thread (no deadlock).
            Task.Run(() => upgrader.UpgradeAsync()).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Data.Common.DbException
                                      or InvalidOperationException)
        {
            logger.LogCritical(ex, "The database could not be upgraded");
            MessageBox.Show(
                "InventoryDesk could not update its database and will close.\n\n" +
                $"If a backup was made, it is in:\n{paths.BackupsFolder}\n\nThe details are in the log in:\n{paths.LogsFolder}",
                "InventoryDesk", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    /// <summary>The three places an unexpected exception can surface. Log every one; never close silently.</summary>
    private void HookCrashHandlers(ILogger<App> logger)
    {
        // UI thread: log it, show a friendly message, keep the app running.
        DispatcherUnhandledException += (_, e) =>
        {
            logger.LogError(e.Exception, "Unhandled exception on the UI thread");
            MessageBox.Show("Something went wrong. The details are in the log.", "InventoryDesk",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
            e.Handled = true;
        };

        // Any other thread: the app will close; log it first so we know why.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            logger.LogCritical(e.ExceptionObject as Exception, "Unhandled exception; the app will close");

        // A Task that failed and was never awaited.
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
