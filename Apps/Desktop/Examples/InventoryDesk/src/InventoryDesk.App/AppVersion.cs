using System.Reflection;

namespace InventoryDesk.App;

/// <summary>The version the user sees (window title, log). Comes from &lt;Version&gt; in Directory.Build.props.</summary>
public static class AppVersion
{
    /// <summary>"1.0.0". The build adds "+commit" when it runs in a Git repository; that part is dropped here.</summary>
    public static string Current { get; } =
        (typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];
}
