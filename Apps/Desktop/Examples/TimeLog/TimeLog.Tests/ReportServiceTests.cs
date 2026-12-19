using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.Tests;

/// <summary>The weekly totals. ReportService is pure calculation, so these tests need no database and no clock.</summary>
public sealed class ReportServiceTests
{
    private static readonly Project Website = new() { Id = 1, Name = "Website", Color = "#5B34C9" };
    private static readonly Project Support = new() { Id = 2, Name = "Support", Color = "#1B7F45" };
    private static readonly DateTime Now = Utc(2026, 3, 6, 17, 0);   // Friday

    private readonly ReportService _reports = new(TimeZoneInfo.Utc);

    private static DateTime Utc(int year, int month, int day, int hour, int minute)
        => new(year, month, day, hour, minute, 0, DateTimeKind.Utc);

    private static TimeEntry Entry(Project project, DateTime start, DateTime? end)
        => new() { ProjectId = project.Id, StartUtc = start, EndUtc = end };

    [Fact]
    public void Weeks_start_on_Monday()
    {
        Assert.Equal(new DateOnly(2026, 3, 2), ReportService.WeekStartOf(new DateOnly(2026, 3, 2)));   // Monday
        Assert.Equal(new DateOnly(2026, 3, 2), ReportService.WeekStartOf(new DateOnly(2026, 3, 8)));   // Sunday
        Assert.Equal(new DateOnly(2026, 3, 9), ReportService.WeekStartOf(new DateOnly(2026, 3, 9)));   // next Monday
    }

    [Fact]
    public void Totals_add_up_per_project_biggest_first()
    {
        TimeEntry[] entries =
        [
            Entry(Website, Utc(2026, 3, 2, 9, 0), Utc(2026, 3, 2, 10, 30)),
            Entry(Support, Utc(2026, 3, 3, 9, 0), Utc(2026, 3, 3, 12, 0)),
            Entry(Website, Utc(2026, 3, 4, 14, 0), Utc(2026, 3, 4, 14, 45)),
        ];

        var report = _reports.BuildWeek(new DateOnly(2026, 3, 4), entries, [Website, Support], Now);

        Assert.Equal(new DateOnly(2026, 3, 2), report.WeekStart);
        Assert.Equal(new[] { "Support", "Website" }, report.Totals.Select(t => t.ProjectName));
        Assert.Equal(TimeSpan.FromHours(3), report.Totals[0].Total);
        Assert.Equal(TimeSpan.FromMinutes(135), report.Totals[1].Total);
        Assert.Equal(TimeSpan.FromMinutes(315), report.GrandTotal);
    }

    [Fact]
    public void Entries_outside_the_week_are_left_out()
    {
        TimeEntry[] entries =
        [
            Entry(Website, Utc(2026, 2, 27, 9, 0), Utc(2026, 2, 27, 10, 0)),   // the Friday before
            Entry(Website, Utc(2026, 3, 9, 9, 0), Utc(2026, 3, 9, 10, 0)),     // the Monday after
        ];

        var report = _reports.BuildWeek(new DateOnly(2026, 3, 4), entries, [Website], Now);

        Assert.Empty(report.Totals);
        Assert.Equal(TimeSpan.Zero, report.GrandTotal);
    }

    [Fact]
    public void An_entry_across_the_end_of_the_week_is_cut_at_midnight()
    {
        TimeEntry[] entries = [Entry(Website, Utc(2026, 3, 8, 23, 0), Utc(2026, 3, 9, 1, 30))];   // Sunday 23:00 to Monday 01:30

        var thisWeek = _reports.BuildWeek(new DateOnly(2026, 3, 8), entries, [Website], Now);
        var nextWeek = _reports.BuildWeek(new DateOnly(2026, 3, 9), entries, [Website], Now);

        Assert.Equal(TimeSpan.FromHours(1), thisWeek.GrandTotal);
        Assert.Equal(TimeSpan.FromMinutes(90), nextWeek.GrandTotal);
    }

    [Fact]
    public void A_running_entry_counts_up_to_now()
    {
        TimeEntry[] entries = [Entry(Website, Utc(2026, 3, 6, 15, 0), end: null)];

        var report = _reports.BuildWeek(new DateOnly(2026, 3, 6), entries, [Website], Now);

        Assert.Equal(TimeSpan.FromHours(2), report.GrandTotal);
    }

    [Fact]
    public void Weeks_follow_the_users_time_zone()
    {
        var plusTwo = TimeZoneInfo.CreateCustomTimeZone("Plus two", TimeSpan.FromHours(2), "Plus two", "Plus two");
        var reports = new ReportService(plusTwo);

        var (start, end) = reports.WeekBoundsUtc(new DateOnly(2026, 3, 4));

        Assert.Equal(Utc(2026, 3, 1, 22, 0), start);   // Monday 00:00 at +2 is Sunday 22:00 UTC
        Assert.Equal(Utc(2026, 3, 8, 22, 0), end);
    }
}
