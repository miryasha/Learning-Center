using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.ViewModels;

/// <summary>
/// The weekly report's controller: the chosen week, the totals per project, and an export command for each format.
/// It loads the week's entries and lets ReportService do the arithmetic.
/// </summary>
public sealed partial class ReportViewModel(
    TimeEntryService entries,
    ProjectService projects,
    ReportService reports,
    IEnumerable<IReportExporter> exporters,
    IFileDialogService files,
    IClock clock) : ObservableObject
{
    /// <summary>Every registered exporter. The screen shows one button per exporter: a new format needs no change here.</summary>
    public IReadOnlyList<IReportExporter> Exporters { get; } = [.. exporters];

    public ObservableCollection<ReportRow> Rows { get; } = [];

    /// <summary>Any day in the chosen week (the DatePicker). Changing it loads that week.</summary>
    [ObservableProperty]
    private DateTime _week = clock.UtcNow.ToLocalTime().Date;

    [ObservableProperty]
    private string _weekTitle = "";

    [ObservableProperty]
    private string _total = Duration.ToText(TimeSpan.Zero);

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private WeekReport? _report;

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    private string? _message;

    /// <summary>Loads the chosen week. Several loads may overlap (fast clicks on Next): only the latest one is shown.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync()
    {
        var day = DateOnly.FromDateTime(Week);
        var (fromUtc, toUtc) = reports.WeekBoundsUtc(day);
        var weekEntries = await entries.ListAsync(fromUtc, toUtc);
        var allProjects = await projects.ListAsync(includeArchived: true);
        if (DateOnly.FromDateTime(Week) != day)
            return;   // the user already chose another week

        var report = reports.BuildWeek(day, weekEntries, allProjects, clock.UtcNow);
        Report = report;
        WeekTitle = "Week of " + report.WeekStart.ToDateTime(TimeOnly.MinValue).ToString("D", CultureInfo.CurrentCulture);
        Total = Duration.ToText(report.GrandTotal);
        Rows.Clear();
        foreach (var total in report.Totals)
            Rows.Add(ReportRow.Create(total));
    }

    [RelayCommand]
    private void PreviousWeek() => Week = Week.AddDays(-7);

    [RelayCommand]
    private void NextWeek() => Week = Week.AddDays(7);

    [RelayCommand]
    private void ThisWeek() => Week = clock.UtcNow.ToLocalTime().Date;

    /// <summary>Asks where to save, then writes the shown report with the chosen exporter.</summary>
    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync(IReportExporter? exporter)
    {
        if (exporter is null || Report is null)
            return;

        Error = null;
        Message = null;
        var suggested = $"timelog-week-{Report.WeekStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}{exporter.FileExtension}";
        var path = files.AskSaveFile(suggested);
        if (path is null)
            return;   // the user canceled

        try
        {
            await exporter.WriteAsync(path, Report);
            Message = $"Saved the report as {Path.GetFileName(path)}.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error = $"Could not save the report: {ex.Message}";
        }
    }

    private bool CanExport() => Report is not null;

    partial void OnWeekChanged(DateTime value) => LoadCommand.Execute(null);
}
