using System.Globalization;
using TimeLog.Models;

namespace TimeLog.ViewModels;

/// <summary>One line of the entries list under the timer, ready to show: local times, the project's name, the length.</summary>
public sealed record EntryRow(int Id, string Day, string Project, string From, string To, string Length, string Note)
{
    public static EntryRow Create(TimeEntry entry, string projectName)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var start = entry.StartUtc.ToLocalTime();
        var end = entry.EndUtc?.ToLocalTime();
        return new EntryRow(
            entry.Id,
            start.ToString("ddd d MMM", CultureInfo.CurrentCulture),
            projectName,
            start.ToString("t", CultureInfo.CurrentCulture),
            end?.ToString("t", CultureInfo.CurrentCulture) ?? "running",
            end is null ? "" : Duration.ToText(end.Value - start),
            entry.Note);
    }
}
