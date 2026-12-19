using TimeLog.Models;

namespace TimeLog.Services;

/// <summary>
/// Writes a weekly report to a file in one format. Open for extension: a new format is one new class and one line in
/// App.xaml.cs. The report screen receives every registered exporter (IEnumerable&lt;IReportExporter&gt;) and shows a
/// button for each, so nothing that already works is edited.
/// </summary>
public interface IReportExporter
{
    /// <summary>The name on the button: "CSV", "JSON".</summary>
    string Format { get; }

    /// <summary>The file extension, with the dot: ".csv".</summary>
    string FileExtension { get; }

    /// <summary>Writes the report to <paramref name="path"/>, replacing the file. Throws IOException if it cannot.</summary>
    Task WriteAsync(string path, WeekReport report);
}
