namespace TimeLog.Tests;

/// <summary>The report screen: the chosen week's totals, moving between weeks, and exporting with each format.</summary>
public sealed class ReportViewModelTests : IDisposable
{
    private readonly TestServices _app = new();

    public void Dispose() => _app.Dispose();

    private static DateTime Day(int day, int hour, int minute) => new(2026, 3, day, hour, minute, 0, DateTimeKind.Utc);

    private async Task AddWeekOfWorkAsync()
    {
        var website = await _app.AddProjectAsync("Website");
        var support = await _app.AddProjectAsync("Support");
        await _app.Entries.AddAsync(website.Id, Day(2, 9, 0), Day(2, 10, 30), "");
        await _app.Entries.AddAsync(website.Id, Day(3, 9, 0), Day(3, 9, 45), "");
        await _app.Entries.AddAsync(support.Id, Day(3, 13, 0), Day(3, 13, 30), "");
    }

    [Fact]
    public async Task Loading_shows_this_weeks_totals_per_project()
    {
        await AddWeekOfWorkAsync();
        var vm = _app.Report();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.StartsWith("Week of ", vm.WeekTitle, StringComparison.Ordinal);
        Assert.Equal(new[] { "Website 2:15", "Support 0:30" }, vm.Rows.Select(r => $"{r.Project} {r.Time}"));
        Assert.Equal("2:45", vm.Total);
    }

    [Fact]
    public async Task Previous_week_shows_the_week_before()
    {
        await AddWeekOfWorkAsync();
        var vm = _app.Report();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.PreviousWeekCommand.Execute(null);
        await WaitForLoadAsync(vm);

        Assert.Empty(vm.Rows);
        Assert.Equal("0:00", vm.Total);
        Assert.Equal(new DateOnly(2026, 2, 23), vm.Report!.WeekStart);
    }

    [Fact]
    public async Task There_is_one_export_per_registered_format()
    {
        var vm = _app.Report();

        Assert.Equal(new[] { "CSV", "JSON" }, vm.Exporters.Select(e => e.Format));
        Assert.False(vm.ExportCommand.CanExecute(vm.Exporters[0]));   // nothing loaded yet

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.ExportCommand.CanExecute(vm.Exporters[0]));
    }

    [Fact]
    public async Task Export_asks_where_and_writes_the_report_there()
    {
        await AddWeekOfWorkAsync();
        var vm = _app.Report();
        await vm.LoadCommand.ExecuteAsync(null);
        _app.Files.Answer = _app.TempFile("my-week.csv");

        await vm.ExportCommand.ExecuteAsync(vm.Exporters.Single(e => e.Format == "CSV"));

        Assert.Equal("timelog-week-2026-03-02.csv", Assert.Single(_app.Files.Suggested));
        Assert.Equal("Saved the report as my-week.csv.", vm.Message);
        Assert.Contains("2026-03-02,Website,2.25,135", await File.ReadAllLinesAsync(_app.Files.Answer));
    }

    [Fact]
    public async Task A_canceled_export_writes_nothing()
    {
        await AddWeekOfWorkAsync();
        var vm = _app.Report();
        await vm.LoadCommand.ExecuteAsync(null);
        _app.Files.Answer = null;

        await vm.ExportCommand.ExecuteAsync(vm.Exporters[1]);

        Assert.Null(vm.Message);
        Assert.Null(vm.Error);
    }

    /// <summary>Changing the week starts a load (as a DatePicker would); wait for that load to finish.</summary>
    private static Task WaitForLoadAsync(ViewModels.ReportViewModel vm) => vm.LoadCommand.ExecutionTask ?? Task.CompletedTask;
}
