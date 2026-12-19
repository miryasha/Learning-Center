using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.ViewModels;

/// <summary>
/// The timer screen's controller: the selected project, the elapsed time, StartCommand and StopCommand, and "add time
/// you forgot". It decides <i>when</i> Start is allowed (a project is chosen, no timer runs); TimeEntryService decides
/// the rules and this class only shows their messages.
/// </summary>
public sealed partial class TimerViewModel(
    TimeEntryService entries,
    ProjectService projects,
    UserSettingsStore settings,
    IClock clock) : ObservableObject, IDisposable
{
    /// <summary>How many entries the list under the timer shows.</summary>
    public const int RecentCount = 20;

    private Dictionary<int, string> _projectNames = [];
    private CancellationTokenSource? _ticking;

    /// <summary>The projects you can start a timer on: the active ones.</summary>
    public ObservableCollection<Project> Projects { get; } = [];

    /// <summary>The newest entries, newest first.</summary>
    public ObservableCollection<EntryRow> Entries { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddEntryCommand))]
    private Project? _selectedProject;

    [ObservableProperty]
    private string _note = "";

    /// <summary>The entry whose timer runs, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRunning))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    private TimeEntry? _running;

    [ObservableProperty]
    private string _elapsed = Duration.ToClockText(TimeSpan.Zero);

    [ObservableProperty]
    private string _runningText = "No timer running.";

    /// <summary>The day of a forgotten entry (a DatePicker), in local time.</summary>
    [ObservableProperty]
    private DateTime? _entryDate = clock.UtcNow.ToLocalTime().Date;

    [ObservableProperty]
    private string _entryFrom = "09:00";

    [ObservableProperty]
    private string _entryTo = "10:00";

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    private string? _message;

    public bool IsRunning => Running is not null;

    [RelayCommand]
    private async Task LoadAsync()
    {
        // Ask the database everything first, then change the screen in one step with no await in between. A project
        // the user clicks while the database answers is read below, after the waiting, so the load never undoes it.
        var all = await projects.ListAsync(includeArchived: true);
        var running = await entries.FindRunningAsync();

        var keep = SelectedProject?.Id;
        _projectNames = all.ToDictionary(p => p.Id, p => p.Name);
        Projects.Clear();
        foreach (var project in all.Where(p => !p.IsArchived))
            Projects.Add(project);

        // The running timer's project first, then what was selected, then the project used last time.
        Running = running;
        var wanted = Running?.ProjectId ?? keep ?? settings.Load().LastProjectId;
        SelectedProject = Projects.FirstOrDefault(p => p.Id == wanted);
        await RefreshEntriesAsync();
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAsync()
    {
        ClearMessages();
        var project = SelectedProject!;
        try
        {
            Running = await entries.StartAsync(project.Id, Note);
        }
        catch (BusinessRuleException ex)
        {
            Error = ex.Message;
            return;
        }

        settings.Save(settings.Load() with { LastProjectId = project.Id });
        Note = "";
        await RefreshEntriesAsync();
    }

    private bool CanStart() => SelectedProject is not null && Running is null;

    [RelayCommand(CanExecute = nameof(CanStop))]
    private async Task StopAsync()
    {
        ClearMessages();
        TimeEntry stopped;
        try
        {
            stopped = await entries.StopAsync();
        }
        catch (BusinessRuleException ex)
        {
            Error = ex.Message;
            Running = await entries.FindRunningAsync();
            return;
        }

        Running = null;
        Message = $"Stopped: {Duration.ToText(stopped.EndUtc!.Value - stopped.StartUtc)} on {NameOf(stopped.ProjectId)}.";
        await RefreshEntriesAsync();
    }

    private bool CanStop() => Running is not null;

    /// <summary>Adds time the user forgot to track, on the selected project, from the day and the two times typed.</summary>
    [RelayCommand(CanExecute = nameof(CanAddEntry))]
    private async Task AddEntryAsync()
    {
        ClearMessages();
        if (EntryDate is not { } day
            || !TimeOnly.TryParse(EntryFrom, CultureInfo.CurrentCulture, out var from)
            || !TimeOnly.TryParse(EntryTo, CultureInfo.CurrentCulture, out var to))
        {
            Error = "Choose a day and type the times like 09:00 and 10:30.";
            return;
        }

        DateTime startUtc, endUtc;
        try
        {
            startUtc = LocalToUtc(day, from);
            endUtc = LocalToUtc(day, to);
        }
        catch (ArgumentException)
        {
            Error = "That time does not exist on that day, because the clocks changed. Choose another time.";
            return;
        }

        var project = SelectedProject!;
        try
        {
            var entry = await entries.AddAsync(project.Id, startUtc, endUtc, Note);
            Message = $"Added {Duration.ToText(entry.EndUtc!.Value - entry.StartUtc)} on {project.Name}.";
        }
        catch (BusinessRuleException ex)
        {
            Error = ex.Message;
            return;
        }

        Note = "";
        await RefreshEntriesAsync();
    }

    private bool CanAddEntry() => SelectedProject is not null;

    /// <summary>Shows how long the timer has run. A clock tick calls it every second; a test calls it after moving the FakeClock.</summary>
    public void UpdateElapsed()
    {
        if (Running is null)
        {
            Elapsed = Duration.ToClockText(TimeSpan.Zero);
            RunningText = "No timer running.";
            return;
        }

        var time = clock.UtcNow - Running.StartUtc;
        Elapsed = Duration.ToClockText(time < TimeSpan.Zero ? TimeSpan.Zero : time);   // a start rounded up is a moment ahead
        RunningText = $"Running on {NameOf(Running.ProjectId)} since {Running.StartUtc.ToLocalTime().ToString("t", CultureInfo.CurrentCulture)}";
    }

    public void Dispose() => StopTicking();

    partial void OnRunningChanged(TimeEntry? value)
    {
        StopTicking();
        UpdateElapsed();
        if (value is null)
            return;

        _ticking = new CancellationTokenSource();
        _ = TickAsync(_ticking.Token);
    }

    /// <summary>
    /// Updates the elapsed time once a second while the timer runs. PeriodicTimer is plain .NET (no WPF types here), and
    /// in the app the code after each await runs back on the UI thread, so setting Elapsed is safe.
    /// </summary>
    private async Task TickAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
                UpdateElapsed();
        }
        catch (OperationCanceledException)
        {
            // The timer was stopped: nothing to do.
        }
    }

    private void StopTicking()
    {
        _ticking?.Cancel();
        _ticking?.Dispose();
        _ticking = null;
    }

    private async Task RefreshEntriesAsync()
    {
        var recent = await entries.RecentAsync(RecentCount);
        Entries.Clear();
        foreach (var entry in recent)
            Entries.Add(EntryRow.Create(entry, NameOf(entry.ProjectId)));
    }

    private string NameOf(int projectId) => _projectNames.GetValueOrDefault(projectId, "a project");

    private void ClearMessages()
    {
        Error = null;
        Message = null;
    }

    private static DateTime LocalToUtc(DateTime day, TimeOnly time)
        => TimeZoneInfo.ConvertTimeToUtc(DateOnly.FromDateTime(day).ToDateTime(time), TimeZoneInfo.Local);
}
