using TimeLog.Models;

namespace TimeLog.Tests;

/// <summary>
/// Proves the timer screen without opening a window: Start is disabled until a project is chosen; Stop ends the running
/// entry; the rules' messages reach the screen. The ViewModel talks to the real services over SQLite in memory.
/// </summary>
public sealed class TimerViewModelTests : IDisposable
{
    private readonly TestServices _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Start_is_disabled_until_a_project_is_chosen()
    {
        await _app.AddProjectAsync("Website");
        using var vm = _app.Timer();
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Null(vm.SelectedProject);
        Assert.False(vm.StartCommand.CanExecute(null));

        vm.SelectedProject = vm.Projects.Single();

        Assert.True(vm.StartCommand.CanExecute(null));
        Assert.False(vm.StopCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(1)]   // the projects
    [InlineData(2)]   // the running timer
    [InlineData(3)]   // the recent entries
    public async Task A_project_picked_while_the_page_loads_stays_picked_whichever_query_is_slow(int slowQuery)
    {
        // On a busy PC the database takes a moment. A click in that moment must not be undone when the answer arrives.
        await _app.AddProjectAsync("Website");
        await _app.AddProjectAsync("Support");
        using var vm = _app.Timer();
        await vm.LoadCommand.ExecuteAsync(null);

        _app.Gate.HoldQuery(slowQuery);
        var load = vm.LoadCommand.ExecuteAsync(null);   // the page is shown again and waits for the database
        await _app.Gate.Reached;
        vm.SelectedProject = vm.Projects.Single(p => p.Name == "Support");   // the user clicks meanwhile
        _app.Gate.Release();
        await load;

        Assert.Equal("Support", vm.SelectedProject?.Name);
        Assert.True(vm.StartCommand.CanExecute(null));
    }

    [Fact]
    public async Task Starting_runs_the_timer_and_turns_Start_off_and_Stop_on()
    {
        await _app.AddProjectAsync("Website");
        _app.Clock.ItIsNow(9, 0);
        using var vm = _app.Timer();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedProject = vm.Projects.Single();
        vm.Note = "Home page";

        await vm.StartCommand.ExecuteAsync(null);

        Assert.True(vm.IsRunning);
        Assert.False(vm.StartCommand.CanExecute(null));
        Assert.True(vm.StopCommand.CanExecute(null));
        Assert.StartsWith("Running on Website since ", vm.RunningText, StringComparison.Ordinal);
        Assert.Equal("", vm.Note);
        Assert.Equal("running", Assert.Single(vm.Entries).To);
    }

    [Fact]
    public async Task Stop_ends_the_running_entry()
    {
        await _app.AddProjectAsync("Website");
        _app.Clock.ItIsNow(9, 0);
        using var vm = _app.Timer();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedProject = vm.Projects.Single();
        await vm.StartCommand.ExecuteAsync(null);
        _app.Clock.MoveOn(25);

        await vm.StopCommand.ExecuteAsync(null);

        Assert.False(vm.IsRunning);
        Assert.Null(await _app.Entries.FindRunningAsync());
        Assert.Equal("Stopped: 0:25 on Website.", vm.Message);
        Assert.Equal("0:25", Assert.Single(vm.Entries).Length);
        Assert.True(vm.StartCommand.CanExecute(null));
    }

    [Fact]
    public async Task Elapsed_shows_how_long_the_timer_has_run()
    {
        await _app.AddProjectAsync("Website");
        _app.Clock.ItIsNow(9, 0);
        using var vm = _app.Timer();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedProject = vm.Projects.Single();
        await vm.StartCommand.ExecuteAsync(null);

        _app.Clock.MoveOn(25);
        vm.UpdateElapsed();

        Assert.Equal("0:25:00", vm.Elapsed);
    }

    [Fact]
    public async Task Forgotten_time_is_added_on_the_chosen_project()
    {
        await _app.AddProjectAsync("Website");
        using var vm = _app.Timer();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedProject = vm.Projects.Single();
        vm.EntryDate = new DateTime(2026, 3, 2);
        vm.EntryFrom = "09:00";
        vm.EntryTo = "10:30";

        await vm.AddEntryCommand.ExecuteAsync(null);

        Assert.Null(vm.Error);
        Assert.Equal("Added 1:30 on Website.", vm.Message);
        Assert.Equal("1:30", Assert.Single(vm.Entries).Length);
    }

    [Fact]
    public async Task A_broken_rule_shows_its_message_and_adds_nothing()
    {
        await _app.AddProjectAsync("Website");
        using var vm = _app.Timer();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedProject = vm.Projects.Single();
        vm.EntryDate = new DateTime(2026, 3, 2);
        vm.EntryFrom = "09:00";
        vm.EntryTo = "10:30";
        await vm.AddEntryCommand.ExecuteAsync(null);

        vm.EntryFrom = "10:00";
        vm.EntryTo = "11:00";
        await vm.AddEntryCommand.ExecuteAsync(null);

        Assert.StartsWith("This overlaps the entry from ", vm.Error, StringComparison.Ordinal);
        Assert.Null(vm.Message);
        Assert.Single(vm.Entries);
    }

    [Fact]
    public async Task Times_that_cannot_be_read_ask_for_the_right_form()
    {
        await _app.AddProjectAsync("Website");
        using var vm = _app.Timer();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedProject = vm.Projects.Single();
        vm.EntryFrom = "nine";

        await vm.AddEntryCommand.ExecuteAsync(null);

        Assert.Equal("Choose a day and type the times like 09:00 and 10:30.", vm.Error);
    }

    [Fact]
    public async Task Archived_projects_are_not_offered()
    {
        await _app.AddProjectAsync("Website");
        var old = await _app.AddProjectAsync("Old client");
        await _app.Projects.SetArchivedAsync(old.Id, archived: true);
        using var vm = _app.Timer();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "Website" }, vm.Projects.Select(p => p.Name));
    }

    [Fact]
    public async Task After_a_restart_the_running_timer_and_its_project_are_shown()
    {
        await _app.AddProjectAsync("Website");
        _app.Clock.ItIsNow(9, 0);
        using (var before = _app.Timer())
        {
            await before.LoadCommand.ExecuteAsync(null);
            before.SelectedProject = before.Projects.Single();
            await before.StartCommand.ExecuteAsync(null);
        }

        _app.Clock.MoveOn(90);
        using var after = _app.Timer();
        await after.LoadCommand.ExecuteAsync(null);

        Assert.True(after.IsRunning);
        Assert.Equal("Website", after.SelectedProject?.Name);
        Assert.Equal("1:30:00", after.Elapsed);
    }

    [Fact]
    public async Task The_project_used_last_is_chosen_again_at_the_next_start()
    {
        await _app.AddProjectAsync("Website");
        var support = await _app.AddProjectAsync("Support");
        _app.Settings.Save(new UserSettings { LastProjectId = support.Id });
        using var vm = _app.Timer();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Support", vm.SelectedProject?.Name);
    }
}
