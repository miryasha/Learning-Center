using System.Globalization;
using System.IO;
using System.Text;
using TimeLog.Models;

namespace TimeLog.Services;

/// <summary>The report as CSV, for a spreadsheet: one row per project. Numbers use a dot, whatever the PC's language.</summary>
public sealed class CsvReportExporter : IReportExporter
{
    public string Format => "CSV";

    public string FileExtension => ".csv";

    public Task WriteAsync(string path, WeekReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var csv = new StringBuilder();
        csv.AppendLine("Week,Project,Hours,Minutes");
        foreach (var row in report.Totals)
        {
            csv.Append(report.WeekStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
               .Append(Quote(row.ProjectName)).Append(',')
               .Append(row.Total.TotalHours.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
               .Append(((int)row.Total.TotalMinutes).ToString(CultureInfo.InvariantCulture))
               .AppendLine();
        }

        return File.WriteAllTextAsync(path, csv.ToString(), Encoding.UTF8);
    }

    /// <summary>A field with a comma, a quote or a line break goes in quotes, with its quotes doubled.</summary>
    private static string Quote(string field)
        => field.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? "\"" + field.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : field;
}
