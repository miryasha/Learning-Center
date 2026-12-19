using System.Diagnostics;
using System.Reflection;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using FlaUI.UIA3;

namespace InventoryDesk.UiTests;

/// <summary>
/// One running copy of the app, with its own data folder, and small helpers to find and use controls by AutomationId.
/// Uses UI Automation patterns (Invoke, Value, Toggle, SelectionItem), not the mouse, so the test does not fight the user.
/// </summary>
public sealed class AppSession : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly Application _app;

    // UI Automation gives up on a window after 2 seconds by default; a busy PC starting the app can take longer.
    // Wait as long as every other step here does.
    private readonly UIA3Automation _automation = new() { ConnectionTimeout = Timeout };

    public AppSession(string dataFolder)
    {
        DataFolder = dataFolder;
        var start = new ProcessStartInfo(AppExePath()) { UseShellExecute = false };
        start.ArgumentList.Add("--data-dir");
        start.ArgumentList.Add(dataFolder);

        _app = Application.Launch(start);
        try
        {
            Window = _app.GetMainWindow(_automation, Timeout)
                     ?? throw new InvalidOperationException("The main window did not appear. Look in the log: " + dataFolder);
        }
        catch
        {
            Dispose();   // a constructor that throws is never disposed: close the app here, or it stays open
            throw;
        }
    }

    public string DataFolder { get; }

    public Window Window { get; }

    public bool HasExited => _app.HasExited;

    public AutomationElement Find(string automationId)
        => Retry.WhileNull(() => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)),
                           Timeout, throwOnTimeout: true, timeoutMessage: $"No control with AutomationId '{automationId}'").Result!;

    public void Click(string automationId) => Find(automationId).AsButton().Invoke();

    public void Type(string automationId, string text) => Find(automationId).AsTextBox().Text = text;

    public bool IsEnabled(string automationId) => Find(automationId).IsEnabled;

    public void SetChecked(string automationId, bool value) => Find(automationId).AsCheckBox().IsChecked = value;

    public bool? IsChecked(string automationId) => Find(automationId).AsCheckBox().IsChecked;

    /// <summary>A TextBlock's UI Automation name is its text.</summary>
    public string TextOf(string automationId) => Find(automationId).Name;

    /// <summary>Waits until the TextBlock shows exactly <paramref name="expected"/>, then returns; fails with what it saw.</summary>
    public void WaitForText(string automationId, string expected)
    {
        var ok = Retry.WhileFalse(() => SafeText(automationId) == expected, Timeout).Result;
        Assert.True(ok, $"'{automationId}' should say '{expected}' but says '{SafeText(automationId)}'");
    }

    /// <summary>Waits until the TextBlock's text starts with <paramref name="start"/>, then returns the whole text.</summary>
    public string WaitForTextStartingWith(string automationId, string start)
    {
        var ok = Retry.WhileFalse(() => SafeText(automationId)?.StartsWith(start, StringComparison.Ordinal) == true, Timeout).Result;
        Assert.True(ok, $"'{automationId}' should start with '{start}' but says '{SafeText(automationId)}'");
        return SafeText(automationId)!;
    }

    /// <summary>The grid's rows (waits for at least one).</summary>
    public AutomationElement[] Rows(string gridAutomationId)
        => Retry.WhileEmpty(
            () => Find(gridAutomationId).FindAllChildren(cf => cf.ByControlType(ControlType.DataItem)), Timeout).Result ?? [];

    /// <summary>
    /// Answers a Yes/No message box that the app opened over its window. Finds the buttons by their Windows control IDs
    /// (6 is Yes, 7 is No), which do not change with the language of Windows.
    /// </summary>
    public void Answer(string dialogTitle, bool yes)
    {
        var dialog = Retry.WhileNull(() => Window.ModalWindows.FirstOrDefault(w => w.Title == dialogTitle), Timeout,
                                     throwOnTimeout: true, timeoutMessage: $"No message box titled '{dialogTitle}'").Result!;
        var button = dialog.FindFirstDescendant(cf => cf.ByAutomationId(yes ? "6" : "7"))
                     ?? throw new InvalidOperationException($"'{dialogTitle}' has no {(yes ? "Yes" : "No")} button");
        button.AsButton().Invoke();
    }

    /// <summary>Waits for the process to end by itself (it was not asked to close).</summary>
    public void WaitForExit()
    {
        var exited = Retry.WhileFalse(() => _app.HasExited, Timeout).Result;
        Assert.True(exited, "The app did not exit by itself.");
    }

    /// <summary>Selects the grid row at <paramref name="index"/> the way a click would.</summary>
    public void SelectRow(string gridAutomationId, int index)
    {
        var rows = Rows(gridAutomationId);
        Assert.True(index < rows.Length, $"'{gridAutomationId}' has {rows.Length} rows; wanted row {index}.");
        rows[index].Patterns.SelectionItem.Pattern.Select();
    }

    /// <summary>Saves a picture of the window next to the data, for whoever reads a failed test.</summary>
    public string Screenshot(string name)
    {
        var path = Path.Combine(DataFolder, name + ".png");
        WindowPicture.Save(Window.Properties.NativeWindowHandle.Value, path);
        return path;
    }

    /// <summary>
    /// Saves a picture of this step into the folder named by INVENTORYDESK_UI_SCREENSHOTS, when it is set.
    /// Lets anyone see every screen without building the app: set the variable, run the UI tests, open the folder.
    /// </summary>
    public void Snap(string name)
    {
        var folder = Environment.GetEnvironmentVariable("INVENTORYDESK_UI_SCREENSHOTS");
        if (string.IsNullOrWhiteSpace(folder))
            return;

        Directory.CreateDirectory(folder);
        Thread.Sleep(300);   // let the last change finish drawing
        WindowPicture.Save(Window.Properties.NativeWindowHandle.Value, Path.Combine(folder, name + ".png"));
    }

    /// <summary>Closes the window like a user and waits for the process to end.</summary>
    public void CloseAndWait()
    {
        Window.Close();
        var exited = Retry.WhileFalse(() => _app.HasExited, Timeout).Result;
        Assert.True(exited, "The app did not exit after its window was closed.");
    }

    public void Dispose()
    {
        if (!_app.HasExited)
            _app.Kill();
        _app.Dispose();
        _automation.Dispose();
    }

    private string? SafeText(string automationId)
        => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId))?.Name;

    /// <summary>docs\guide\sample-products.csv: the file the README's walkthrough imports.</summary>
    public static string SampleCsvPath()
    {
        var path = Path.GetFullPath(typeof(AppSession).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                                                               .Single(a => a.Key == "SampleCsvPath").Value!);
        return File.Exists(path) ? path : throw new FileNotFoundException("The sample CSV file is missing", path);
    }

    private static string AppExePath()
    {
        var path = Environment.GetEnvironmentVariable("INVENTORYDESK_APP_EXE")
                   ?? typeof(AppSession).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                                                 .Single(a => a.Key == "AppExePath").Value!;
        path = Path.GetFullPath(path);
        return File.Exists(path) ? path : throw new FileNotFoundException("Build the app first: dotnet build", path);
    }
}
