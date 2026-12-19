using System.Globalization;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using Xunit.Sdk;

namespace TimeLog.Tests.UiTests;

/// <summary>The UI tests run one at a time (one desktop), after the other tests.</summary>
[CollectionDefinition("UI", DisableParallelization = true)]
public sealed class UiTestGroup;

/// <summary>
/// The whole app, as a user meets it: the real TimeLog.exe, a real database file, a real log, driven through Windows UI
/// Automation. Each test gets an empty data folder under %TEMP% (never the real %LocalAppData%\Contoso\TimeLog).
/// If a test fails, a screenshot is saved in that folder and the path is printed.
/// </summary>
[Trait("Category", "UI")]
[Collection("UI")]
public sealed class EndToEndTests : IDisposable
{
    private static readonly string Monday = "2026-03-02";   // ISO dates are read the same way in every language

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "TimeLog.UiTests", Guid.NewGuid().ToString("N"));
    private bool _keepFolder;

    public void Dispose()
    {
        if (_keepFolder)
            return;   // a test failed: its database and log stay for whoever reads the failure
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Left behind on purpose if the app still holds a file; it is in %TEMP%.
        }
    }

    [Fact]
    public void A_user_tracks_time_and_sees_it_in_the_weekly_report()
    {
        using var app = new AppSession(_folder);
        try
        {
            Assert.Equal("TimeLog 1.0.0", app.Window.Title);
            app.WaitForText("RunningText", "No timer running.");
            Assert.False(app.IsEnabled("Start"));   // no project yet

            // Projects: add two, archive one.
            app.Click("ShowProjects");
            app.Type("NewProjectName", "Website");
            app.Click("AddProject");
            app.WaitForText("ProjectsMessage", "Added Website.");
            app.Type("NewProjectName", "Support");
            app.Click("AddProject");
            app.WaitForText("ProjectsMessage", "Added Support.");
            app.Type("NewProjectName", "website");
            app.Click("AddProject");
            app.WaitForText("ProjectsError", "There is already a project called website.");
            app.Select("ProjectsList", "Support");
            app.Click("ToggleArchive");
            app.WaitForText("ProjectsMessage", "Archived Support. Its time stays in the reports.");
            app.Snap("01-projects");

            // Timer: Start stays off until a project is chosen; archived projects are not offered.
            app.Click("ShowTimer");
            Retry.WhileFalse(() => app.ItemNames("ProjectList").Count == 1, AppSession.Timeout);
            Assert.Equal(new[] { "Website" }, app.ItemNames("ProjectList"));
            Assert.False(app.IsEnabled("Start"));
            app.Select("ProjectList", "Website");
            app.Type("Note", "Home page");
            app.Click("Start");
            app.WaitForTextStartingWith("RunningText", "Running on Website since ");
            Assert.False(app.IsEnabled("Start"));
            app.Snap("02-timer-running");
            app.Click("Stop");
            app.WaitForTextStartingWith("Message", "Stopped: ");
            app.WaitForText("RunningText", "No timer running.");
            app.WaitForCell("EntriesGrid", "Home page");

            // Time I forgot: added, then an overlapping entry is refused with the rule's message.
            app.Type("EntryDate", Monday);
            app.Type("EntryFrom", "09:00");
            app.Type("EntryTo", "10:30");
            app.Click("AddEntry");
            app.WaitForText("Message", "Added 1:30 on Website.");
            app.Type("EntryFrom", "10:00");
            app.Type("EntryTo", "11:00");
            app.Click("AddEntry");
            app.WaitForTextStartingWith("Error", "This overlaps the entry from ");
            app.Snap("03-overlap-refused");
            app.Type("EntryFrom", "10:30");
            app.Type("EntryTo", "11:15");
            app.Click("AddEntry");
            app.WaitForText("Message", "Added 0:45 on Website.");

            // The weekly report for that week: 1:30 + 0:45 on Website.
            app.Click("ShowReport");
            app.Type("Week", "2026-03-04");
            app.WaitForText("WeekTitle", "Week of " + new DateTime(2026, 3, 2).ToString("D", CultureInfo.CurrentCulture));
            app.WaitForText("WeekTotal", "2:15");
            app.WaitForCell("TotalsGrid", "Website");
            app.Snap("04-weekly-report");

            // Export: one button per format. CSV opens the real Save As dialog with a suggested name; cancel writes nothing.
            Assert.True(app.IsEnabled("ExportCSV") && app.IsEnabled("ExportJSON"));
            app.Click("ExportCSV");
            Assert.StartsWith("timelog-week-2026-03-02", app.CancelSaveAs(), StringComparison.Ordinal);
            Assert.False(app.IsShown("ReportMessage"));   // canceled: no "Saved the report as ..."

            // Dark theme: the page really turns dark (read from a picture of the window).
            app.Click("ShowTimer");
            app.WaitForTheme(dark: false);
            app.SetChecked("DarkTheme", true);
            app.WaitForTheme(dark: true);
            app.Snap("05-dark-theme");
            app.SetChecked("DarkTheme", false);
            app.WaitForTheme(dark: false);

            app.CloseAndWait();
        }
        catch (Exception ex)
        {
            throw Failed(app, ex, "failure");
        }

        // The files a support person would look for.
        Assert.True(File.Exists(Path.Combine(_folder, "timelog.db")));
        Assert.Contains("\"Light\"", File.ReadAllText(Path.Combine(_folder, "usersettings.json")), StringComparison.Ordinal);
        var log = File.ReadAllText(Directory.GetFiles(Path.Combine(_folder, "logs"), "timelog-*.log").Single());
        Assert.Contains("Applied migrations", log, StringComparison.Ordinal);
        Assert.Contains("TimeLog 1.0.0 started", log, StringComparison.Ordinal);
    }

    [Fact]
    public void The_data_the_running_timer_and_the_theme_are_still_there_after_a_restart()
    {
        using (var first = new AppSession(_folder))
        {
            try
            {
                first.Click("ShowProjects");
                first.Type("NewProjectName", "Writing");
                first.Click("AddProject");
                first.WaitForText("ProjectsMessage", "Added Writing.");
                first.Click("ShowTimer");
                first.Select("ProjectList", "Writing");   // picked the moment it appears, even while the page still loads
                first.Type("Note", "Chapter 1");
                first.Type("EntryDate", Monday);
                first.Type("EntryFrom", "13:00");
                first.Type("EntryTo", "14:00");
                first.Click("AddEntry");
                first.WaitForText("Message", "Added 1:00 on Writing.");
                first.Click("Start");
                first.WaitForTextStartingWith("RunningText", "Running on Writing since ");
                first.SetChecked("DarkTheme", true);
                first.CloseAndWait();
            }
            catch (Exception ex)
            {
                throw Failed(first, ex, "failure-before-restart");
            }
        }

        using var second = new AppSession(_folder);
        try
        {
            second.WaitForTextStartingWith("RunningText", "Running on Writing since ");
            Assert.True(second.IsSelected("ProjectList", "Writing"));
            second.WaitForCell("EntriesGrid", "Chapter 1");
            Assert.True(second.IsChecked("DarkTheme"));
            second.WaitForTheme(dark: true);
            second.Snap("06-after-restart");
            second.Click("Stop");
            second.WaitForTextStartingWith("Message", "Stopped: ");
            second.CloseAndWait();
        }
        catch (Exception ex)
        {
            throw Failed(second, ex, "failure-after-restart");
        }
    }

    [Fact]
    public void A_second_copy_on_the_same_data_folder_says_it_is_already_open_and_closes()
    {
        using var first = new AppSession(_folder);
        using var automation = new UIA3Automation();
        using var second = Application.Launch(AppSession.StartInfo(_folder));
        try
        {
            var message = second.GetMainWindow(automation, AppSession.Timeout);
            Assert.NotNull(message);
            Assert.NotNull(message.FindFirstDescendant(cf => cf.ByControlType(ControlType.Text).And(cf.ByName("TimeLog is already open."))));

            var ok = message.FindFirstDescendant(cf => cf.ByAutomationId("2"));   // the message box's OK button
            Assert.NotNull(ok);
            ok.AsButton().Invoke();

            var exited = Retry.WhileFalse(() => second.HasExited, AppSession.Timeout).Result;
            Assert.True(exited, "The second copy should close after its message.");
            Assert.False(first.HasExited, "The first copy must keep running.");
            first.WaitForText("RunningText", "No timer running.");
            first.CloseAndWait();
        }
        finally
        {
            if (!second.HasExited)
                second.Kill();
        }
    }

    /// <summary>
    /// Keeps the data folder (database, log) and puts a screenshot's path in the failure message. xUnit does not show
    /// what a test writes to the console, so the message is the one place a reader is sure to look.
    /// </summary>
    private XunitException Failed(AppSession app, Exception ex, string name)
    {
        _keepFolder = true;
        var picture = app.HasExited ? "none (the app had already closed)" : app.Screenshot(name);
        var state = app.HasExited ? "closed" : app.IsResponding ? "running and responding" : "not responding (its UI thread is busy or stuck)";
        return new XunitException(
            $"{ex.Message}{Environment.NewLine}The app: {state}{Environment.NewLine}Screenshot: {picture}{Environment.NewLine}Data folder and log: {_folder}", ex);
    }
}
