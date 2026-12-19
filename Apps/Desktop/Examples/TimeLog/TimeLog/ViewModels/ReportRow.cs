using System.Globalization;
using TimeLog.Models;

namespace TimeLog.ViewModels;

/// <summary>One line of the weekly report, ready to show: "2:15" and "2.25" hours.</summary>
public sealed record ReportRow(string Project, string Color, string Time, string Hours)
{
    public static ReportRow Create(ProjectTotal total)
    {
        ArgumentNullException.ThrowIfNull(total);
        return new ReportRow(total.ProjectName, total.Color, Duration.ToText(total.Total),
                             total.Total.TotalHours.ToString("0.00", CultureInfo.CurrentCulture));
    }
}
