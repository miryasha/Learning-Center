using TimeLog.Services;

namespace TimeLog.Tests;

/// <summary>The project rules, against SQLite in memory.</summary>
public sealed class ProjectServiceTests : IDisposable
{
    private readonly TestServices _app = new();

    public void Dispose() => _app.Dispose();

    private ProjectService Projects => _app.Projects;

    [Fact]
    public async Task A_project_is_saved_with_its_name_trimmed()
    {
        var project = await Projects.AddAsync("  Website  ", "#0E6FB8");

        var saved = Assert.Single(await Projects.ListAsync(includeArchived: false));
        Assert.Equal(project.Id, saved.Id);
        Assert.Equal("Website", saved.Name);
        Assert.Equal("#0E6FB8", saved.Color);
    }

    [Fact]
    public async Task A_name_is_required()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Projects.AddAsync("   ", "#0E6FB8"));

        Assert.Equal("Type a name for the project.", refused.Message);
    }

    [Fact]
    public async Task Two_projects_cannot_share_a_name_even_in_another_case()
    {
        await Projects.AddAsync("Website", "#0E6FB8");

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Projects.AddAsync("WEBSITE", "#0E6FB8"));

        Assert.Equal("There is already a project called WEBSITE.", refused.Message);
    }

    [Fact]
    public async Task A_name_longer_than_the_limit_is_refused()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Projects.AddAsync(new string('x', ProjectService.NameMaxLength + 1), "#0E6FB8"));

        Assert.Equal("A project name can be at most 60 characters.", refused.Message);
    }

    [Fact]
    public async Task A_color_must_be_a_hex_color()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Projects.AddAsync("Website", "blue"));

        Assert.Equal("Choose a color.", refused.Message);
    }

    [Fact]
    public async Task Renaming_keeps_names_unique_but_allows_a_change_of_case()
    {
        var website = await Projects.AddAsync("Website", "#0E6FB8");
        await Projects.AddAsync("Support", "#0E6FB8");

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Projects.RenameAsync(website.Id, "support"));
        var renamed = await Projects.RenameAsync(website.Id, "WEBSITE");

        Assert.Equal("There is already a project called support.", refused.Message);
        Assert.Equal("WEBSITE", renamed.Name);
    }

    [Fact]
    public async Task Archived_projects_are_listed_last_and_can_be_restored()
    {
        var old = await Projects.AddAsync("Archive me", "#0E6FB8");
        await Projects.AddAsync("Website", "#0E6FB8");

        await Projects.SetArchivedAsync(old.Id, archived: true);
        var active = await Projects.ListAsync(includeArchived: false);
        var all = await Projects.ListAsync(includeArchived: true);
        await Projects.SetArchivedAsync(old.Id, archived: false);

        Assert.Equal(new[] { "Website" }, active.Select(p => p.Name));
        Assert.Equal(new[] { "Website", "Archive me" }, all.Select(p => p.Name));
        Assert.Equal(2, (await Projects.ListAsync(includeArchived: false)).Count);
    }

    [Fact]
    public async Task A_project_with_a_running_timer_cannot_be_archived()
    {
        var website = await Projects.AddAsync("Website", "#0E6FB8");
        await _app.Entries.StartAsync(website.Id, "");

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => Projects.SetArchivedAsync(website.Id, archived: true));

        Assert.Equal("The timer is running on Website. Stop it before you archive the project.", refused.Message);
    }
}
