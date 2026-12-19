using System.Globalization;
using System.IO;
using System.Text.Json;
using TimeLog.Models;

namespace TimeLog.Services;

/// <summary>The report as JSON, for another program to read.</summary>
public sealed class JsonReportExporter : IReportExporter
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public string Format => "JSON";

    public string FileExtension => ".json";

    public async Task WriteAsync(string path, WeekReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var document = new
        {
            WeekStart = report.WeekStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            WeekEnd = report.WeekEnd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TotalMinutes = (int)report.GrandTotal.TotalMinutes,
            Projects = report.Totals.Select(t => new
            {
                Project = t.ProjectName,
                Minutes = (int)t.Total.TotalMinutes,
                Hours = Math.Round(t.Total.TotalHours, 2),
            }),
        };

        await using var file = File.Create(path);
        await JsonSerializer.SerializeAsync(file, document, Options);
    }
}
