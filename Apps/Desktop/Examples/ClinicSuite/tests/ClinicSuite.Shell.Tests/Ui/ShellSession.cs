using System.Diagnostics;
using System.Reflection;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using FlaUI.UIA3;

namespace ClinicSuite.Shell.Tests.Ui;

/// <summary>
/// One running ClinicSuite desktop, pointed at a server address, with its own folder for logs, and small helpers to
/// find and use controls by AutomationId. UI Automation patterns only (Invoke, Value, SelectionItem, ExpandCollapse),
/// never the mouse, so the test does not fight whoever is using the computer.
/// </summary>
public sealed class ShellSession : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private readonly Application _app;

    // UI Automation gives up on a window after 2 seconds by default; a busy PC starting the app can take longer.
    // Wait as long as every other step here does.
    private readonly UIA3Automation _automation = new() { ConnectionTimeout = Timeout };

    public ShellSession(string folder, Uri apiBaseUrl)
    {
        ArgumentNullException.ThrowIfNull(apiBaseUrl);
        Folder = folder;
        var start = new ProcessStartInfo(ExePath()) { UseShellExecute = false };
        start.ArgumentList.Add("--data-dir");
        start.ArgumentList.Add(folder);
        start.ArgumentList.Add("--Api:BaseUrl");
        start.ArgumentList.Add(apiBaseUrl.ToString());

        _app = Application.Launch(start);
        try
        {
            Window = _app.GetMainWindow(_automation, Timeout)
                     ?? throw new InvalidOperationException("The main window did not appear. Look in the log: " + folder);
        }
        catch
        {
            Dispose();   // a constructor that throws is never disposed: close the app here, or it stays open
            throw;
        }
    }

    public string Folder { get; }

    public Window Window { get; }

    public AutomationElement Find(string automationId)
        => Retry.WhileNull(() => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)),
                           Timeout, throwOnTimeout: true, timeoutMessage: $"No control with AutomationId '{automationId}'").Result!;

    public bool Exists(string automationId) => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)) is not null;

    public void Click(string automationId)
    {
        var button = Find(automationId).AsButton();
        var enabled = Retry.WhileFalse(() => button.IsEnabled, Timeout).Result;
        Assert.True(enabled, $"'{automationId}' stayed disabled.");
        button.Invoke();
    }

    public void Type(string automationId, string text) => Find(automationId).AsTextBox().Text = text;

    public bool IsEnabled(string automationId) => Find(automationId).IsEnabled;

    /// <summary>Opens the drop-down, selects the item with this name, closes it: what a user does with the mouse.</summary>
    public void Choose(string comboAutomationId, string itemName)
    {
        var combo = Find(comboAutomationId);
        var expander = combo.Patterns.ExpandCollapse.Pattern;
        expander.Expand();
        try
        {
            var item = Retry.WhileNull(() => FindItem(combo, itemName),
                                       Timeout, throwOnTimeout: true, timeoutMessage: $"'{comboAutomationId}' has no item '{itemName}'").Result!;
            item.Patterns.SelectionItem.Pattern.Select();
        }
        finally
        {
            expander.Collapse();
        }
    }

    /// <summary>
    /// A long drop-down only creates the items it shows (virtualization). ItemContainer finds the others by name, and
    /// VirtualizedItem.Realize creates them, as scrolling would.
    /// </summary>
    private static AutomationElement? FindItem(AutomationElement combo, string name)
    {
        var shown = combo.FindFirstDescendant(cf => cf.ByControlType(ControlType.ListItem).And(cf.ByName(name)));
        if (shown is not null)
        {
            return shown;
        }
        var hidden = combo.Patterns.ItemContainer.PatternOrDefault?.FindItemByProperty(null, combo.Automation.PropertyLibrary.Element.Name, name);
        hidden?.Patterns.VirtualizedItem.PatternOrDefault?.Realize();
        return hidden;
    }

    /// <summary>Selects the first grid row that shows <paramref name="text"/> in one of its cells.</summary>
    public void SelectRowWith(string gridAutomationId, string text)
    {
        var row = Retry.WhileNull(() => Find(gridAutomationId)
                                      .FindAllChildren(cf => cf.ByControlType(ControlType.DataItem))
                                      .FirstOrDefault(r => r.FindFirstDescendant(cf => cf.ByName(text)) is not null),
                                  Timeout, throwOnTimeout: true, timeoutMessage: $"'{gridAutomationId}' has no row showing '{text}'").Result!;
        row.Patterns.SelectionItem.Pattern.Select();
    }

    /// <summary>A TextBlock's UI Automation name is its text.</summary>
    public string? TextOf(string automationId) => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId))?.Name;

    /// <summary>Waits until the text is exactly <paramref name="expected"/>; fails with what it saw.</summary>
    public void WaitForText(string automationId, string expected)
    {
        var ok = Retry.WhileFalse(() => TextOf(automationId) == expected, Timeout).Result;
        Assert.True(ok, $"'{automationId}' should say '{expected}' but says '{TextOf(automationId)}'");
    }

    /// <summary>Waits until the text starts with <paramref name="start"/> (for text that ends with a date or an amount).</summary>
    public void WaitForTextStartingWith(string automationId, string start)
    {
        var ok = Retry.WhileFalse(() => TextOf(automationId)?.StartsWith(start, StringComparison.Ordinal) == true, Timeout).Result;
        Assert.True(ok, $"'{automationId}' should start with '{start}' but says '{TextOf(automationId)}'");
    }

    /// <summary>Waits until a control is gone (a collapsed control is not in the UI Automation tree).</summary>
    public void WaitUntilGone(string automationId)
    {
        var gone = Retry.WhileTrue(() => Exists(automationId), Timeout).Result;
        Assert.True(gone, $"'{automationId}' is still on screen.");
    }

    /// <summary>Saves a picture of the window next to the logs, for whoever reads a failed test.</summary>
    public string Screenshot(string name)
    {
        var path = Path.Combine(Folder, name + ".png");
        WindowPicture.Save(Window.Properties.NativeWindowHandle.Value, path);
        return path;
    }

    /// <summary>
    /// Saves a picture of this step into the folder named by CLINICSUITE_UI_SCREENSHOTS, when it is set: anyone can see
    /// every screen without building the app. The pictures in docs/screenshots come from here.
    /// </summary>
    public void Snap(string name)
    {
        var folder = Environment.GetEnvironmentVariable("CLINICSUITE_UI_SCREENSHOTS");
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }
        Directory.CreateDirectory(folder);
        Thread.Sleep(300);   // let the last change finish drawing
        WindowPicture.Save(Window.Properties.NativeWindowHandle.Value, Path.Combine(folder, name + ".png"));
    }

    /// <summary>Closes the window like a user and waits for the process to end.</summary>
    public void CloseAndWait()
    {
        Window.Close();
        var exited = Retry.WhileFalse(() => _app.HasExited, Timeout).Result;
        Assert.True(exited, "The desktop app did not exit after its window was closed.");
    }

    public void Dispose()
    {
        if (!_app.HasExited)
        {
            _app.Kill();
        }
        _app.Dispose();
        _automation.Dispose();
    }

    private static string ExePath()
    {
        var path = Environment.GetEnvironmentVariable("CLINICSUITE_SHELL_EXE")
                   ?? typeof(ShellSession).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ShellExePath").Value!;
        path = Path.GetFullPath(path);
        return File.Exists(path) ? path : throw new FileNotFoundException("Build the solution first: dotnet build", path);
    }
}
