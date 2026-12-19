using InventoryDesk.Core.Products;
using InventoryDesk.Data;

namespace InventoryDesk.Tests;

/// <summary>
/// The architecture, written down as tests: if someone breaks a dependency rule, the build goes red
/// instead of the rule quietly eroding. (Module 08 explains the rules.)
/// </summary>
public class ArchitectureTests
{
    [Fact]
    public void Core_references_no_ui_no_database_and_no_other_project()
    {
        var references = typeof(Product).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        string[] forbidden = ["PresentationFramework", "PresentationCore", "WindowsBase", "Microsoft.EntityFrameworkCore",
                              "Microsoft.Data.Sqlite", "InventoryDesk.Data", "InventoryDesk.App"];
        Assert.DoesNotContain(references, name => forbidden.Any(f => name.StartsWith(f, StringComparison.Ordinal)));
    }

    [Fact]
    public void Data_never_references_the_app_or_wpf()
    {
        var references = typeof(AppDbContext).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        Assert.DoesNotContain("InventoryDesk.App", references);
        Assert.DoesNotContain("PresentationFramework", references);
    }

    [Fact]
    public void Only_App_xaml_cs_mentions_the_Data_project()
    {
        var offenders = SourceFiles("src", "InventoryDesk.App")
            .Where(f => Path.GetFileName(f) != "App.xaml.cs")
            .Where(f => File.ReadAllText(f).Contains("InventoryDesk.Data", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void ViewModels_never_use_WPF_types_so_they_can_be_tested_without_a_window()
    {
        var offenders = SourceFiles("src", "InventoryDesk.App")
            .Where(f => f.EndsWith("ViewModel.cs", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("System.Windows", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(offenders);
    }

    private static IEnumerable<string> SourceFiles(params string[] folder)
    {
        var root = Path.Combine([RepositoryRoot(), .. folder]);
        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }

    /// <summary>Walks up from the test's bin folder to the folder that holds InventoryDesk.slnx.</summary>
    internal static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "InventoryDesk.slnx")))
                return dir.FullName;
        }

        throw new InvalidOperationException("Could not find InventoryDesk.slnx above " + AppContext.BaseDirectory);
    }
}
