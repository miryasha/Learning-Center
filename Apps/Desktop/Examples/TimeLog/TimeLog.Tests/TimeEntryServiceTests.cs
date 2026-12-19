using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.Tests;

/// <summary>
/// Proves the time-entry rules: a second timer is refused, overlapping entries are refused, times round to the
/// configured minutes. Real SQL against SQLite in memory, and a fake clock (no waiting).
/// </summary>
public sealed class TimeEntryServiceTests : IDisposable
{
    private readonly TestServices _app = new();
    private Project _website = null!;

    public void Dispose() => _app.Dispose();

    private TimeEntryService Entries => _app.Entries;

    private async Task<int> WebsiteAsync() => (_website ??= await _app.AddProjectAsync("Website")).Id;

    private DateTime Today(int hour, int minute) => _app.Clock.UtcNow.Date.AddHours(hour).AddMinutes(minute);

    [Fact]
    public async Task Starting_records_the_start_rounded_to_the_nearest_five_minutes()
    {
        _app.Clock.ItIsNow(9, 2);
        var first = await Entries.StartAsync(await WebsiteAsync(), "");
        await Entries.StopAsync();
        _app.Clock.ItIsNow(9, 13);

        var second = await Entries.StartAsync(await WebsiteAsync(), "");

        Assert.Equal(Today(9, 0), first.StartUtc);
        Assert.Equal(Today(9, 15), second.StartUtc);
    }

    [Fact]
    public async Task A_second_timer_is_refused_while_one_runs()
    {
        _app.Clock.ItIsNow(9, 0);
        await Entries.StartAsync(await WebsiteAsync(), "");
        var support = await _app.AddProjectAsync("Support");
        _app.Clock.MoveOn(10);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Entries.StartAsync(support.Id, ""));

        Assert.Equal("A timer is already running on Website. Stop it first.", refused.Message);
        var running = await Entries.FindRunningAsync();
        Assert.Equal(_website.Id, running!.ProjectId);
    }

    [Fact]
    public async Task Stopping_ends_the_running_entry_at_the_rounded_time()
    {
        _app.Clock.ItIsNow(9, 0);
        await Entries.StartAsync(await WebsiteAsync(), "Home page");
        _app.Clock.MoveOn(27);

        var stopped = await Entries.StopAsync();

        Assert.Equal(Today(9, 25), stopped.EndUtc);
        Assert.Equal("Home page", stopped.Note);
        Assert.Null(await Entries.FindRunningAsync());
    }

    [Fact]
    public async Task Stopping_when_no_timer_runs_is_refused()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(Entries.StopAsync);

        Assert.Equal("No timer is running.", refused.Message);
    }

    [Fact]
    public async Task A_forgotten_entry_that_overlaps_another_is_refused_and_nothing_is_saved()
    {
        var website = await WebsiteAsync();
        await Entries.AddAsync(website, Today(9, 0), Today(10, 30), "");

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Entries.AddAsync(website, Today(10, 0), Today(11, 0), ""));

        Assert.StartsWith("This overlaps the entry from ", refused.Message, StringComparison.Ordinal);
        Assert.Single(await Entries.ListAsync(Today(0, 0), Today(24, 0)));
    }

    [Fact]
    public async Task Entries_that_only_touch_are_allowed()
    {
        var website = await WebsiteAsync();
        await Entries.AddAsync(website, Today(9, 0), Today(10, 30), "");

        await Entries.AddAsync(website, Today(10, 30), Today(11, 15), "");

        Assert.Equal(2, (await Entries.ListAsync(Today(0, 0), Today(24, 0))).Count);
    }

    [Fact]
    public async Task A_forgotten_entry_that_overlaps_the_running_timer_is_refused()
    {
        _app.Clock.ItIsNow(11, 0);
        await Entries.StartAsync(await WebsiteAsync(), "");
        _app.Clock.MoveOn(60);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Entries.AddAsync(_website.Id, Today(11, 30), Today(11, 45), ""));

        Assert.StartsWith("This overlaps the timer running since ", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task If_the_PC_clock_goes_back_starting_inside_an_entry_is_refused()
    {
        await Entries.AddAsync(await WebsiteAsync(), Today(9, 0), Today(10, 30), "");
        _app.Clock.ItIsNow(10, 0);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Entries.StartAsync(_website.Id, ""));

        Assert.Contains("overlaps", refused.Message, StringComparison.Ordinal);
        Assert.Null(await Entries.FindRunningAsync());
    }

    [Fact]
    public async Task A_forgotten_entry_cannot_end_in_the_future()
    {
        var website = await WebsiteAsync();
        _app.Clock.ItIsNow(10, 0);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Entries.AddAsync(website, Today(9, 0), Today(11, 0), ""));

        Assert.StartsWith("An entry cannot end in the future.", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_end_must_be_after_the_start()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(
            async () => await Entries.AddAsync(await WebsiteAsync(), Today(10, 0), Today(9, 0), ""));

        Assert.Equal("The end must be after the start.", refused.Message);
    }

    [Fact]
    public async Task An_entry_that_rounds_to_nothing_is_refused()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(
            async () => await Entries.AddAsync(await WebsiteAsync(), Today(9, 0), Today(9, 2), ""));

        Assert.StartsWith("Times round to the nearest 5 minutes", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Forgotten_times_are_rounded_too()
    {
        var entry = await Entries.AddAsync(await WebsiteAsync(), Today(8, 58), Today(10, 33), "");

        Assert.Equal(Today(9, 0), entry.StartUtc);
        Assert.Equal(Today(10, 35), entry.EndUtc);
    }

    [Fact]
    public async Task Time_cannot_be_tracked_on_an_archived_project()
    {
        var website = await WebsiteAsync();
        await _app.Projects.SetArchivedAsync(website, archived: true);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Entries.StartAsync(website, ""));

        Assert.StartsWith("Website is archived.", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Starting_without_a_project_is_refused()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Entries.StartAsync(projectId: 999, ""));

        Assert.Equal("Choose a project first.", refused.Message);
    }

    [Fact]
    public async Task A_note_longer_than_the_limit_is_refused()
    {
        var note = new string('x', TimeEntryService.NoteMaxLength + 1);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(async () => await Entries.StartAsync(await WebsiteAsync(), note));

        Assert.Equal("A note can be at most 500 characters.", refused.Message);
    }

    [Fact]
    public async Task Times_come_back_from_the_database_as_UTC()
    {
        await Entries.AddAsync(await WebsiteAsync(), Today(9, 0), Today(10, 0), "");

        var entry = Assert.Single(await Entries.RecentAsync(10));

        Assert.Equal(DateTimeKind.Utc, entry.StartUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, entry.EndUtc!.Value.Kind);
    }

    [Fact]
    public async Task The_list_holds_entries_that_touch_the_period_including_a_running_one()
    {
        var website = await WebsiteAsync();
        await Entries.AddAsync(website, Today(7, 0), Today(8, 0), "before");
        await Entries.AddAsync(website, Today(8, 30), Today(9, 30), "across the start");
        _app.Clock.ItIsNow(11, 0);
        await Entries.StartAsync(website, "running");

        var list = await Entries.ListAsync(Today(9, 0), Today(12, 0));

        Assert.Equal(new[] { "across the start", "running" }, list.Select(e => e.Note));
    }
}
