using System.Reflection;

namespace ClinicSuite.Shell;

public static class ShellVersion
{
    /// <summary>The version from Directory.Build.props (or the Git tag in CI), without the "+commit" suffix.</summary>
    public static string Current { get; } =
        (typeof(ShellVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];
}
