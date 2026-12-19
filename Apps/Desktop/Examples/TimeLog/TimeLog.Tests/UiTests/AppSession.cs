using System.Diagnostics;
using System.Reflection;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using FlaUI.UIA3;

namespace TimeLog.Tests.UiTests;

/// <summary>
/// One running copy of TimeLog.exe, with its own data folder, and small helpers to find and use controls by AutomationId.
/// Uses UI Automation patterns only (Invoke, Value, Toggle, SelectionItem), never the mouse or the keyboard, so a test
/// does not fight the person at the PC, and other UI tests can run at the same time.
/// </summary>
public sealed class AppSession : IDisposable
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly Application _app;

    // UI Automation gives up on a window after 2 seconds by default; a busy PC starting the app can take longer.
    // Wait as long as every other step here does.
    private readonly UIA3Automation _automation = new() { ConnectionTimeout = Timeout };

    public AppSession(string dataFolder)
    {
        DataFolder = dataFolder;
        _app = Application.Launch(StartInfo(dataFolder));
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

    /// <summary>False when the window has not answered Windows for about 5 seconds: the app's UI thread is busy or stuck.</summary>
    public bool IsResponding
    {
        get
        {
            using var process = Process.GetProcessById(_app.ProcessId);
            return process.Responding;
        }
    }

    /// <summary>How to start the app: the built TimeLog.exe (or TIMELOG_APP_EXE) with --data-dir.</summary>
    public static ProcessStartInfo StartInfo(string dataFolder)
    {
        var start = new ProcessStartInfo(AppExePath()) { UseShellExecute = false };
        start.ArgumentList.Add("--data-dir");
        start.ArgumentList.Add(dataFolder);
        return start;
    }

    public AutomationElement Find(string automationId)
        => Retry.WhileNull(() => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)),
                           Timeout, throwOnTimeout: true, timeoutMessage: $"No control with AutomationId '{automationId}'").Result!;

    /// <summary>Presses a button through the Invoke pattern (WPF runs the click right after the call returns).</summary>
    public void Click(string automationId)
    {
        var button = Find(automationId).AsButton();
        var enabled = Retry.WhileFalse(() => button.IsEnabled, Timeout).Result;
        Assert.True(enabled, $"'{automationId}' stayed disabled.");
        button.Invoke();
    }

    public void Type(string automationId, string text) => Find(automationId).Patterns.Value.Pattern.SetValue(text);

    public bool IsEnabled(string automationId) => Find(automationId).IsEnabled;

    /// <summary>True if the control is on screen now. A collapsed message (no text) is not. Does not wait.</summary>
    public bool IsShown(string automationId) => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)) is not null;

    public void SetChecked(string automationId, bool value) => Find(automationId).AsCheckBox().IsChecked = value;

    public bool? IsChecked(string automationId) => Find(automationId).AsCheckBox().IsChecked;

    /// <summary>A TextBlock's UI Automation name is its text.</summary>
    public string TextOf(string automationId) => Find(automationId).Name;

    /// <summary>Waits until the TextBlock shows exactly <paramref name="expected"/>; fails with what it saw.</summary>
    public void WaitForText(string automationId, string expected)
    {
        var ok = Retry.WhileFalse(() => SafeText(automationId) == expected, Timeout).Result;
        Assert.True(ok, $"'{automationId}' should say '{expected}' but says '{SafeText(automationId)}'");
    }

    /// <summary>Waits until the TextBlock's text starts with <paramref name="start"/>; fails with what it saw.</summary>
    public void WaitForTextStartingWith(string automationId, string start)
    {
        var ok = Retry.WhileFalse(() => SafeText(automationId)?.StartsWith(start, StringComparison.Ordinal) == true, Timeout).Result;
        Assert.True(ok, $"'{automationId}' should start with '{start}' but says '{SafeText(automationId)}'");
    }

    /// <summary>Selects the list item called <paramref name="name"/>, the way a click would (SelectionItem pattern).</summary>
    public void Select(string listAutomationId, string name)
    {
        var item = Retry.WhileNull(() => Find(listAutomationId).FindFirstChild(cf => cf.ByName(name)), Timeout).Result;
        Assert.True(item is not null, $"'{listAutomationId}' has no item '{name}'.");
        item!.Patterns.SelectionItem.Pattern.Select();
    }

    public bool IsSelected(string listAutomationId, string name)
        => Find(listAutomationId).FindFirstChild(cf => cf.ByName(name))?.Patterns.SelectionItem.Pattern.IsSelected.Value == true;

    public IReadOnlyList<string> ItemNames(string listAutomationId)
        => Find(listAutomationId).FindAllChildren(cf => cf.ByControlType(ControlType.ListItem)).Select(i => i.Name).ToList();

    /// <summary>Waits until a grid shows a cell with exactly this text.</summary>
    public void WaitForCell(string gridAutomationId, string text)
    {
        var found = Retry.WhileNull(() => Find(gridAutomationId).FindFirstDescendant(cf => cf.ByName(text)), Timeout).Result;
        Assert.True(found is not null, $"'{gridAutomationId}' has no cell '{text}'.");
    }

    /// <summary>
    /// Reads the file name the Save As dialog suggests, then presses Cancel. Only UI Automation, no keys. (The dialog
    /// ignores a file name set through UI Automation, so the tests never save through it: the ViewModel tests prove
    /// what happens after the user picks a file.)
    /// </summary>
    public string CancelSaveAs()
    {
        var dialog = Retry.WhileNull(() => Window.ModalWindows.FirstOrDefault(), Timeout).Result;
        Assert.True(dialog is not null, "The Save As dialog did not open.");
        var fileName = Retry.WhileNull(() => dialog!.FindFirstDescendant(cf => cf.ByAutomationId("FileNameControlHost")), Timeout).Result;
        Assert.True(fileName is not null, "The Save As dialog has no file name box.");
        var box = fileName!.Patterns.Value.Pattern;
        Retry.WhileFalse(() => !string.IsNullOrEmpty(box.Value.Value), Timeout);
        var suggested = box.Value.Value;

        var cancel = dialog!.FindFirstChild(cf => cf.ByAutomationId("2").And(cf.ByControlType(ControlType.Button)));
        Assert.True(cancel is not null, "The Save As dialog has no Cancel button.");
        cancel!.AsButton().Invoke();
        var closed = Retry.WhileFalse(() => Window.ModalWindows.Length == 0, Timeout).Result;
        Assert.True(closed, "The Save As dialog did not close.");
        return suggested;
    }

    /// <summary>
    /// Waits until the page background (a pixel in the left margin, near the bottom) is dark or light, read from a
    /// PrintWindow picture of the window. Proves the theme really changed on screen, not just a setting.
    /// </summary>
    public void WaitForTheme(bool dark)
    {
        var handle = Window.Properties.NativeWindowHandle.Value;
        var brightness = 0f;
        var ok = Retry.WhileFalse(() =>
        {
            using var picture = WindowPicture.Capture(handle);
            brightness = picture.GetPixel(8, picture.Height - 60).GetBrightness();
            return dark ? brightness < 0.2f : brightness > 0.8f;
        }, Timeout, TimeSpan.FromMilliseconds(200)).Result;
        if (!ok)
        {
            Assert.Fail($"The page should be {(dark ? "dark" : "light")}, but in the picture its brightness is {brightness:0.00}. " +
                        $"On the screen itself, that point is {WindowPicture.DescribeOnScreen(handle, 8, 60)}.");
        }
    }

    /// <summary>Saves a picture of the window for whoever reads a failed test, in %TEMP%\TimeLog.UiTests\failures.</summary>
    public string Screenshot(string name)
    {
        var folder = Path.Combine(Path.GetTempPath(), "TimeLog.UiTests", "failures");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{name}.png");
        WindowPicture.Save(Window.Properties.NativeWindowHandle.Value, path);
        return path;
    }

    /// <summary>
    /// Saves a picture of this step into the folder named by TIMELOG_UI_SCREENSHOTS, when it is set. Lets anyone see
    /// every screen without building the app: set the variable, run the UI tests, open the folder.
    /// </summary>
    public void Snap(string name)
    {
        var folder = Environment.GetEnvironmentVariable("TIMELOG_UI_SCREENSHOTS");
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

    private static string AppExePath()
    {
        var path = Environment.GetEnvironmentVariable("TIMELOG_APP_EXE")
                   ?? typeof(AppSession).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                                                 .Single(a => a.Key == "AppExePath").Value!;
        path = Path.GetFullPath(path);
        return File.Exists(path) ? path : throw new FileNotFoundException("Build the app first: dotnet build", path);
    }
}
