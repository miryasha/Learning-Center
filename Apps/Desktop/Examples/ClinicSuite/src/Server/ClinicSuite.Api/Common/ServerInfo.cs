using System.Reflection;

namespace ClinicSuite.Api.Common;

public static class ServerInfo
{
    /// <summary>The version from Directory.Build.props (or the Git tag in CI), without the "+commit" suffix.</summary>
    public static string Version { get; } =
        (typeof(ServerInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];
}
