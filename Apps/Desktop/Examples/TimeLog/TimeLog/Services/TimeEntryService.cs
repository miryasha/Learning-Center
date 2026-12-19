using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TimeLog.Data;
using TimeLog.Models;

namespace TimeLog.Services;

/// <summary>
/// The time-entry rules, in one place: only one timer runs at a time; entries never overlap; times round to the
/// configured minutes; no entry on an archived project or in the future. A broken rule throws
/// <see cref="BusinessRuleException"/>. In an app this small the service uses the EF Core context factory directly
/// (no repository layer): one short-lived context per operation.
/// </summary>
public sealed class TimeEntryService(
    IDbContextFactory<TimeLogDbContext> factory,
    IClock clock,
    IOptions<TimeLogOptions> options)
{
    public const int NoteMaxLength = 500;

    private TimeSpan Step => TimeSpan.FromMinutes(options.Value.RoundToMinutes);

    /// <summary>Rounds a time to the nearest step (5 minutes: 09:02 → 09:00, 09:03 → 09:05). Halfway rounds up.</summary>
    public DateTime Round(DateTime utc)
    {
        var step = Step.Ticks;
        return new DateTime((utc.Ticks + step / 2) / step * step, DateTimeKind.Utc);
    }

    /// <summary>The entry whose timer is running, or null.</summary>
    public async Task<TimeEntry?> FindRunningAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.TimeEntries.AsNoTracking().SingleOrDefaultAsync(e => e.EndUtc == null);
    }

    /// <summary>Starts the timer on a project, now. Throws if a timer already runs or the start would overlap an entry.</summary>
    public async Task<TimeEntry> StartAsync(int projectId, string note)
    {
        note = CleanNote(note);
        await using var db = await factory.CreateDbContextAsync();
        await RequireActiveProjectAsync(db, projectId);

        var running = await db.TimeEntries.AsNoTracking().SingleOrDefaultAsync(e => e.EndUtc == null);
        if (running is not null)
        {
            var name = await ProjectNameAsync(db, running.ProjectId);
            throw new BusinessRuleException($"A timer is already running on {name}. Stop it first.");
        }

        var start = Round(clock.UtcNow);
        var overlapping = await db.TimeEntries.AsNoTracking()
            .Where(e => e.EndUtc > start)
            .OrderBy(e => e.StartUtc)
            .FirstOrDefaultAsync();
        if (overlapping is not null)
            throw Overlaps(overlapping);

        var entry = new TimeEntry { ProjectId = projectId, StartUtc = start, Note = note };
        db.TimeEntries.Add(entry);
        await db.SaveChangesAsync();
        return entry;
    }

    /// <summary>Stops the running timer, now, and returns the finished entry. Throws if no timer runs.</summary>
    public async Task<TimeEntry> StopAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var running = await db.TimeEntries.SingleOrDefaultAsync(e => e.EndUtc == null)
                      ?? throw new BusinessRuleException("No timer is running.");

        var end = Round(clock.UtcNow);
        running.EndUtc = end < running.StartUtc ? running.StartUtc : end;   // stopped within the same step
        await db.SaveChangesAsync();
        return running;
    }

    /// <summary>Adds time the user forgot to track. Throws if the times are wrong, in the future, or overlap an entry.</summary>
    public async Task<TimeEntry> AddAsync(int projectId, DateTime startUtc, DateTime endUtc, string note)
    {
        note = CleanNote(note);
        if (endUtc <= startUtc)
            throw new BusinessRuleException("The end must be after the start.");

        var start = Round(startUtc);
        var end = Round(endUtc);
        if (end <= start)
            throw new BusinessRuleException(
                $"Times round to the nearest {options.Value.RoundToMinutes} minutes, so this entry would be empty. Make it longer.");
        if (end > Round(clock.UtcNow))
            throw new BusinessRuleException("An entry cannot end in the future. Use the timer for time you are working now.");

        await using var db = await factory.CreateDbContextAsync();
        await RequireActiveProjectAsync(db, projectId);

        // Two entries overlap when each starts before the other ends. A running entry has no end yet.
        var overlapping = await db.TimeEntries.AsNoTracking()
            .Where(e => e.StartUtc < end && (e.EndUtc == null || e.EndUtc > start))
            .OrderBy(e => e.StartUtc)
            .FirstOrDefaultAsync();
        if (overlapping is not null)
            throw Overlaps(overlapping);

        var entry = new TimeEntry { ProjectId = projectId, StartUtc = start, EndUtc = end, Note = note };
        db.TimeEntries.Add(entry);
        await db.SaveChangesAsync();
        return entry;
    }

    /// <summary>Every entry that touches the period [fromUtc, toUtc), oldest first. A running entry counts as touching.</summary>
    public async Task<IReadOnlyList<TimeEntry>> ListAsync(DateTime fromUtc, DateTime toUtc)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.TimeEntries.AsNoTracking()
            .Where(e => e.StartUtc < toUtc && (e.EndUtc == null || e.EndUtc > fromUtc))
            .OrderBy(e => e.StartUtc)
            .ToListAsync();
    }

    /// <summary>The newest entries, newest first, for the list under the timer.</summary>
    public async Task<IReadOnlyList<TimeEntry>> RecentAsync(int count)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.TimeEntries.AsNoTracking()
            .OrderByDescending(e => e.StartUtc)
            .Take(count)
            .ToListAsync();
    }

    private static string CleanNote(string? note)
    {
        note = (note ?? "").Trim();
        return note.Length <= NoteMaxLength
            ? note
            : throw new BusinessRuleException($"A note can be at most {NoteMaxLength} characters.");
    }

    private static async Task RequireActiveProjectAsync(TimeLogDbContext db, int projectId)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == projectId)
                      ?? throw new BusinessRuleException("Choose a project first.");
        if (project.IsArchived)
            throw new BusinessRuleException($"{project.Name} is archived. Restore it on the Projects page to track time on it.");
    }

    private static async Task<string> ProjectNameAsync(TimeLogDbContext db, int projectId)
        => await db.Projects.Where(p => p.Id == projectId).Select(p => p.Name).SingleOrDefaultAsync() ?? "another project";

    private static BusinessRuleException Overlaps(TimeEntry other)
    {
        var start = other.StartUtc.ToLocalTime();
        var end = other.EndUtc?.ToLocalTime();
        var when = end is null
            ? $"the timer running since {start.ToString("t", CultureInfo.CurrentCulture)}"
            : $"the entry from {start.ToString("t", CultureInfo.CurrentCulture)} to {end.Value.ToString("t", CultureInfo.CurrentCulture)} " +
              $"on {start.ToString("d", CultureInfo.CurrentCulture)}";
        return new BusinessRuleException($"This overlaps {when}. Entries cannot overlap.");
    }
}
