using System.Xml.Linq;

namespace ClinicSuite.Domain.Tests;

/// <summary>
/// The architecture, checked on every build: who may reference whom. These read the .csproj files, so a wrong reference
/// fails here, in a test named for the rule, instead of quietly growing into a tangle (module 08).
/// </summary>
public class ArchitectureTests
{
    private static readonly string Root = FindRoot();

    private static readonly string[] ServerProjects = ["ClinicSuite.Api", "ClinicSuite.Domain", "ClinicSuite.Data"];

    [Fact]
    public void A_module_never_references_another_module()
    {
        foreach (var module in Projects("src/Desktop").Where(p => p.Name.StartsWith("ClinicSuite.Modules.", StringComparison.Ordinal)))
        {
            var others = module.References.Where(r => r.StartsWith("ClinicSuite.Modules.", StringComparison.Ordinal)).ToList();
            Assert.True(others.Count == 0, $"{module.Name} references {string.Join(", ", others)}. Use navigation routes or messages instead.");
        }
    }

    [Fact]
    public void The_desktop_never_references_the_server_side()
    {
        foreach (var project in Projects("src/Desktop"))
        {
            var server = project.References.Intersect(ServerProjects).ToList();
            Assert.True(server.Count == 0, $"{project.Name} references {string.Join(", ", server)}. The desktop only talks to the API, through ApiClient.");
        }
    }

    [Fact]
    public void The_server_never_references_the_desktop()
    {
        foreach (var project in Projects("src/Server"))
        {
            var desktop = project.References.Where(r => !ServerProjects.Contains(r) && r != "ClinicSuite.Contracts").ToList();
            Assert.True(desktop.Count == 0, $"{project.Name} references {string.Join(", ", desktop)}.");
        }
    }

    [Theory]
    [InlineData("src/Server", "ClinicSuite.Domain")]
    [InlineData("src/Shared", "ClinicSuite.Contracts")]
    public void Domain_and_contracts_depend_on_nothing(string folder, string name)
    {
        var project = Projects(folder).Single(p => p.Name == name);

        Assert.Empty(project.References);
        Assert.Empty(project.Packages);
    }

    [Fact]
    public void Package_versions_live_only_in_Directory_Packages_props()
    {
        foreach (var project in Projects("src").Concat(Projects("tests")))
        {
            var pinned = project.Packages.Where(p => p.Version is not null).Select(p => p.Name).ToList();
            Assert.True(pinned.Count == 0, $"{project.Name} sets a version for {string.Join(", ", pinned)}. Put it in Directory.Packages.props.");
        }
    }

    private sealed record ProjectFile(string Name, IReadOnlyList<string> References, IReadOnlyList<(string Name, string? Version)> Packages);

    private static IEnumerable<ProjectFile> Projects(string folder) =>
        Directory.EnumerateFiles(Path.Combine(Root, folder), "*.csproj", SearchOption.AllDirectories).Select(path =>
        {
            var xml = XDocument.Load(path);
            var references = xml.Descendants("ProjectReference")
                .Select(r => Path.GetFileNameWithoutExtension(r.Attribute("Include")!.Value.Replace('\\', '/')))
                .ToList();
            var packages = xml.Descendants("PackageReference")
                .Select(p => ((string)p.Attribute("Include")!, (string?)p.Attribute("Version")))
                .ToList();
            return new ProjectFile(Path.GetFileNameWithoutExtension(path), references, packages);
        });

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "ClinicSuite.slnx")))
        {
            folder = folder.Parent;
        }
        return folder?.FullName ?? throw new InvalidOperationException("ClinicSuite.slnx not found above " + AppContext.BaseDirectory);
    }
}
