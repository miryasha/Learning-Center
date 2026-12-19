namespace TimeLog.Tests;

/// <summary>The projects screen: add, rename, archive and restore, with the rules' messages shown.</summary>
public sealed class ProjectsViewModelTests : IDisposable
{
    private readonly TestServices _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Add_is_disabled_while_the_name_is_blank()
    {
        var vm = _app.ProjectsPage();
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.AddCommand.CanExecute(null));
        vm.NewName = "Website";
        Assert.True(vm.AddCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_project_picked_while_the_list_loads_stays_picked()
    {
        await _app.AddProjectAsync("Website");
        await _app.AddProjectAsync("Support");
        var vm = _app.ProjectsPage();
        await vm.LoadCommand.ExecuteAsync(null);

        _app.Gate.HoldQuery();
        var load = vm.LoadCommand.ExecuteAsync(null);
        await _app.Gate.Reached;
        vm.Selected = vm.Projects.Single(p => p.Name == "Support");
        _app.Gate.Release();
        await load;

        Assert.Equal("Support", vm.Selected?.Name);
    }

    [Fact]
    public async Task Adding_shows_the_new_project_selected_and_clears_the_name()
    {
        var vm = _app.ProjectsPage();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.NewName = "Website";

        await vm.AddCommand.ExecuteAsync(null);

        Assert.Equal("Added Website.", vm.Message);
        Assert.Equal("", vm.NewName);
        Assert.Equal("Website", vm.Selected?.Name);
        Assert.Equal("Website", vm.RenameTo);
        Assert.Single(vm.Projects);
    }

    [Fact]
    public async Task A_duplicate_name_shows_the_rule_message()
    {
        await _app.AddProjectAsync("Website");
        var vm = _app.ProjectsPage();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.NewName = "website";

        await vm.AddCommand.ExecuteAsync(null);

        Assert.Equal("There is already a project called website.", vm.Error);
        Assert.Single(vm.Projects);
    }

    [Fact]
    public async Task Rename_then_archive_then_restore()
    {
        await _app.AddProjectAsync("Website");
        var vm = _app.ProjectsPage();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.Selected = vm.Projects.Single();
        Assert.False(vm.RenameCommand.CanExecute(null));   // the same name: nothing to rename

        vm.RenameTo = "Web shop";
        await vm.RenameCommand.ExecuteAsync(null);
        Assert.Equal("Renamed Website to Web shop.", vm.Message);
        Assert.Equal("Archive", vm.ArchiveButtonText);

        await vm.ToggleArchiveCommand.ExecuteAsync(null);
        Assert.True(vm.Selected!.IsArchived);
        Assert.Equal("Restore", vm.ArchiveButtonText);

        await vm.ToggleArchiveCommand.ExecuteAsync(null);
        Assert.False(vm.Selected!.IsArchived);
        Assert.Equal("Restored Web shop.", vm.Message);
    }
}
