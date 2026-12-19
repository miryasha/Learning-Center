using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TimeLog.Data;
using TimeLog.Models;
using TimeLog.Services;
using TimeLog.Tests.Fakes;
using TimeLog.ViewModels;

namespace TimeLog.Tests;

/// <summary>
/// The real services over an in-memory database, a fake clock and a temporary data folder: what a ViewModel test needs.
/// Times round to 5 minutes, as in appsettings.json. Reports use UTC weeks, so the tests read the same on every PC.
/// </summary>
public sealed class TestServices : IDisposable
{
    private readonly SqliteTestDatabase _database;
    private readonly TestFolder _folder = new();

    public TestServices()
    {
        _database = new SqliteTestDatabase(Gate);
        Paths = new AppPaths(_folder.Path);
        Entries = new TimeEntryService(_database.Factory, Clock, Options.Create(new TimeLogOptions { RoundToMinutes = 5 }));
        Projects = new ProjectService(_database.Factory);
        Settings = new UserSettingsStore(Paths, NullLogger<UserSettingsStore>.Instance);
    }

    public FakeClock Clock { get; } = new();

    /// <summary>Holds a query on request, so a test can act while a screen waits for the database.</summary>
    public QueryGate Gate { get; } = new();

    public AppPaths Paths { get; }

    public TimeEntryService Entries { get; }

    public ProjectService Projects { get; }

    public ReportService Reports { get; } = new(TimeZoneInfo.Utc);

    public UserSettingsStore Settings { get; }

    public FakeFileDialogService Files { get; } = new();

    public string TempFile(string name) => _folder.File(name);

    public Task<Project> AddProjectAsync(string name) => Projects.AddAsync(name, "#5B34C9");

    public TimerViewModel Timer() => new(Entries, Projects, Settings, Clock);

    public ReportViewModel Report()
        => new(Entries, Projects, Reports, [new CsvReportExporter(), new JsonReportExporter()], Files, Clock);

    public ProjectsViewModel ProjectsPage() => new(Projects);

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }
}
