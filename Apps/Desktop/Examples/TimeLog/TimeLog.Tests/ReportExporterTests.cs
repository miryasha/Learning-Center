using System.Text.Json;
using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.Tests;

/// <summary>The two report formats, written to real files in a temporary folder.</summary>
public sealed class ReportExporterTests : IDisposable
{
    private static readonly WeekReport Report = new(
        new DateOnly(2026, 3, 2),
        [
            new ProjectTotal(1, "Website", "#5B34C9", TimeSpan.FromMinutes(135)),
            new ProjectTotal(2, "Support, phone", "#1B7F45", TimeSpan.FromMinutes(30)),
        ]);

    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Csv_has_a_header_and_one_row_per_project_with_dots_in_numbers()
    {
        var file = _folder.File("week.csv");

        await new CsvReportExporter().WriteAsync(file, Report);

        Assert.Equal(
            ["Week,Project,Hours,Minutes", "2026-03-02,Website,2.25,135", "2026-03-02,\"Support, phone\",0.50,30"],
            await File.ReadAllLinesAsync(file));
    }

    [Fact]
    public async Task Json_has_the_week_the_total_and_each_project()
    {
        var file = _folder.File("week.json");

        await new JsonReportExporter().WriteAsync(file, Report);

        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(file));
        var root = json.RootElement;
        Assert.Equal("2026-03-02", root.GetProperty("weekStart").GetString());
        Assert.Equal("2026-03-08", root.GetProperty("weekEnd").GetString());
        Assert.Equal(165, root.GetProperty("totalMinutes").GetInt32());
        var first = root.GetProperty("projects")[0];
        Assert.Equal("Website", first.GetProperty("project").GetString());
        Assert.Equal(2.25, first.GetProperty("hours").GetDouble());
    }

    [Fact]
    public void Each_exporter_names_its_format_and_extension()
    {
        IReportExporter[] exporters = [new CsvReportExporter(), new JsonReportExporter()];

        Assert.Equal(new[] { "CSV", "JSON" }, exporters.Select(e => e.Format));
        Assert.Equal(new[] { ".csv", ".json" }, exporters.Select(e => e.FileExtension));
    }
}
