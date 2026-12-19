using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using TimeLog.Data;
using TimeLog.Services;
using TimeLog.ViewModels;
using TimeLog.Views;

namespace TimeLog;

/// <summary>
/// The composition root: the one place that knows every class. It allows one copy of the app per data folder, builds
/// the Generic Host (dependency injection, settings, logging), hooks the crash handlers, upgrades the database, then
/// shows the main window.
/// </summary>
public partial class App : Application
{
    // Static, so it lives as long as the app (module 10). Released in OnExit.
    private static Mutex? _singleInstance;

    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        var paths = AppPaths.Resolve(e.Args);

        // Two copies writing to one SQLite file and one settings file cause strange bugs: the second copy says so and closes.
        _singleInstance = new Mutex(initiallyOwned: true, paths.SingleInstanceName, out var createdNew);
        if (!createdNew)
        {
            _singleInstance.Dispose();
            _singleInstance = null;
            MessageBox.Show("TimeLog is already open.", "TimeLog");
            Shutdown();
            return;
        }

        base.OnStartup(e);
        UseWindowsRegionalSettings();

        _host = BuildHost(e.Args, paths);
        var logger = _host.Services.GetRequiredService<ILogger<App>>();
        HookCrashHandlers(logger);

        if (!StartHost(logger) || !UpgradeDatabase(logger, paths))
        {
            Shutdown(1);
            return;
        }

        logger.LogInformation("TimeLog {Version} started. Data folder: {Folder}", AppVersion.Current, paths.DataFolder);
        var services = _host.Services;
        services.GetRequiredService<IThemeService>().Apply(services.GetRequiredService<UserSettingsStore>().Load().Theme);

        var window = services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
        services.GetRequiredService<MainViewModel>().ShowTimerCommand.Execute(null);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();   // disposes the services, and flushes and closes the log file
        if (_singleInstance is not null)
        {
            _singleInstance.ReleaseMutex();
            _singleInstance.Dispose();
        }

        base.OnExit(e);
    }

    /// <summary>Builds the host with every registration. Public and static so a test can check that everything resolves.</summary>
    public static IHost BuildHost(string[] args, AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,   // find appsettings.json next to the exe
        });

        // Fail at startup, not on the first click, if a registration is missing.
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        }));

        // Shipped settings: the "TimeLog" section of appsettings.json, read through IOptions<TimeLogOptions>,
        // checked when the host starts so a wrong value stops the app with a clear message.
        var section = builder.Configuration.GetSection(TimeLogOptions.Section);
        builder.Services.AddOptions<TimeLogOptions>()
            .Bind(section)
            .Validate(o => o.RoundToMinutes is >= 1 and <= 60, "TimeLog:RoundToMinutes must be between 1 and 60.")
            .ValidateOnStart();

        // Logging: Serilog writes one file per day under the data folder. EF Core's chatter only from warnings up.
        builder.Services.AddSerilog(log => log
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                Path.Combine(paths.LogsFolder, "timelog-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: section.GetValue(nameof(TimeLogOptions.LogFilesToKeep), 14),
                formatProvider: CultureInfo.InvariantCulture));

        // Data: one SQLite file per user; a short-lived context per operation from the factory; backups; the upgrader.
        builder.Services.AddSingleton(paths);
        builder.Services.AddDbContextFactory<TimeLogDbContext>(o =>
            o.UseSqlite(new SqliteConnectionStringBuilder { DataSource = paths.DatabaseFile }.ToString()));
        builder.Services.AddSingleton<BackupService>();
        builder.Services.AddSingleton<IBackupService>(sp => sp.GetRequiredService<BackupService>());
        builder.Services.AddSingleton<DatabaseUpgrader>();

        // Services: the rules. They keep no state of their own, so one instance each.
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddSingleton<TimeEntryService>();
        builder.Services.AddSingleton<ProjectService>();
        builder.Services.AddSingleton(_ => new ReportService(TimeZoneInfo.Local));
        builder.Services.AddSingleton<UserSettingsStore>();

        // Report formats: the report page shows one button per exporter registered here. A new format is one more line.
        builder.Services.AddSingleton<IReportExporter, CsvReportExporter>();
        builder.Services.AddSingleton<IReportExporter, JsonReportExporter>();

        // UI services (they call WPF or Windows). One dialog class, handed out under each of its two small interfaces.
        builder.Services.AddSingleton<DialogService>();
        builder.Services.AddSingleton<IDialogService>(sp => sp.GetRequiredService<DialogService>());
        builder.Services.AddSingleton<IFileDialogService>(sp => sp.GetRequiredService<DialogService>());
        builder.Services.AddSingleton<IFolderOpener, FolderOpener>();
        builder.Services.AddSingleton<IThemeService, ThemeService>();
        builder.Services.AddSingleton<IUpdateService, UpdateService>();

        // Screens. The shell keeps its three pages for as long as the window is open (a running timer keeps ticking
        // while you look at the report), so they are singletons too.
        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddSingleton<TimerViewModel>();
        builder.Services.AddSingleton<ReportViewModel>();
        builder.Services.AddSingleton<ProjectsViewModel>();
        builder.Services.AddSingleton<MainWindow>();

        return builder.Build();
    }

    /// <summary>Starts the host, which also checks appsettings.json. A wrong value: log it, say which, and close.</summary>
    private bool StartHost(ILogger<App> logger)
    {
        try
        {
            _host!.Start();
            return true;
        }
        catch (OptionsValidationException ex)
        {
            logger.LogCritical(ex, "appsettings.json has a wrong value");
            MessageBox.Show($"TimeLog cannot start: appsettings.json has a wrong value.\n\n{ex.Message}", "TimeLog",
                            MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    /// <summary>Back up (if needed), then migrate. On failure: log, tell the user where the backup is, and close.</summary>
    private bool UpgradeDatabase(ILogger<App> logger, AppPaths paths)
    {
        var upgrader = _host!.Services.GetRequiredService<DatabaseUpgrader>();
        try
        {
            // No window is open yet, so waiting here is fine. Task.Run keeps the awaits off the UI thread (no deadlock).
            Task.Run(upgrader.UpgradeAsync).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Data.Common.DbException
                                      or InvalidOperationException)
        {
            logger.LogCritical(ex, "The database could not be upgraded");
            MessageBox.Show(
                "TimeLog could not update its database and will close.\n\n" +
                $"If a backup was made, it is in:\n{paths.BackupsFolder}\n\nThe details are in the log in:\n{paths.LogsFolder}",
                "TimeLog", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    /// <summary>The three places an unexpected exception can surface. Log every one; never close silently.</summary>
    private void HookCrashHandlers(ILogger<App> logger)
    {
        // UI thread: commands, event handlers, code after await. Log it, show a calm message, keep the app running.
        DispatcherUnhandledException += (_, e) =>
        {
            logger.LogError(e.Exception, "Unhandled exception on the UI thread");
            MessageBox.Show(
                "Something went wrong, and the details were saved to the log (Help › Open log folder).\n" +
                "You can keep working. If it happens again, please send the log to support.",
                "TimeLog", MessageBoxButton.OK, MessageBoxImage.Warning);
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
