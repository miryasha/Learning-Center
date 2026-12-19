using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.ViewModels;

/// <summary>
/// The projects screen's controller: add a project, rename it, archive or restore it. ProjectService holds the rules
/// (name required and unique, no archiving while its timer runs); this class shows their messages.
/// </summary>
public sealed partial class ProjectsViewModel(ProjectService projects) : ObservableObject
{
    /// <summary>The colors a new project can have. Looks, not rules: the service only checks the #RRGGBB form.</summary>
    public static IReadOnlyList<string> Colors { get; } = ["#5B34C9", "#0E6FB8", "#1B7F45", "#B54708", "#B42318", "#6B6680"];

    /// <summary>Every project: active ones first, then archived ones.</summary>
    public ObservableCollection<Project> Projects { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private string _newName = "";

    [ObservableProperty]
    private string _newColor = Colors[0];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RenameCommand))]
    [NotifyCanExecuteChangedFor(nameof(ToggleArchiveCommand))]
    [NotifyPropertyChangedFor(nameof(ArchiveButtonText))]
    private Project? _selected;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RenameCommand))]
    private string _renameTo = "";

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    private string? _message;

    /// <summary>"Archive" for an active project, "Restore" for an archived one.</summary>
    public string ArchiveButtonText => Selected?.IsArchived == true ? "Restore" : "Archive";

    [RelayCommand]
    private async Task LoadAsync()
    {
        var all = await projects.ListAsync(includeArchived: true);
        Show(all, selectId: Selected?.Id);   // read after the wait: a project clicked while the database answered stays
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddAsync()
    {
        await RunAsync(async () =>
        {
            var project = await projects.AddAsync(NewName, NewColor);
            NewName = "";
            Message = $"Added {project.Name}.";
            return project.Id;
        });
    }

    private bool CanAdd() => !string.IsNullOrWhiteSpace(NewName);

    [RelayCommand(CanExecute = nameof(CanRename))]
    private async Task RenameAsync()
    {
        var (id, oldName) = (Selected!.Id, Selected.Name);
        await RunAsync(async () =>
        {
            var project = await projects.RenameAsync(id, RenameTo);
            Message = $"Renamed {oldName} to {project.Name}.";
            return project.Id;
        });
    }

    private bool CanRename() => Selected is not null && !string.IsNullOrWhiteSpace(RenameTo) && RenameTo.Trim() != Selected.Name;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task ToggleArchiveAsync()
    {
        var (id, archive) = (Selected!.Id, !Selected.IsArchived);
        await RunAsync(async () =>
        {
            var project = await projects.SetArchivedAsync(id, archive);
            Message = archive
                ? $"Archived {project.Name}. Its time stays in the reports."
                : $"Restored {project.Name}.";
            return project.Id;
        });
    }

    private bool HasSelection() => Selected is not null;

    partial void OnSelectedChanged(Project? value) => RenameTo = value?.Name ?? "";

    /// <summary>Runs one change; shows a broken rule's message, or reloads the list and selects the changed project.</summary>
    private async Task RunAsync(Func<Task<int>> change)
    {
        Error = null;
        Message = null;
        int changedId;
        try
        {
            changedId = await change();
        }
        catch (BusinessRuleException ex)
        {
            Error = ex.Message;
            return;
        }

        await ReloadAsync(changedId);
    }

    /// <summary>After a change: shows the list with the changed project selected.</summary>
    private async Task ReloadAsync(int selectId) => Show(await projects.ListAsync(includeArchived: true), selectId);

    private void Show(IReadOnlyList<Project> all, int? selectId)
    {
        Projects.Clear();
        foreach (var project in all)
            Projects.Add(project);
        Selected = Projects.FirstOrDefault(p => p.Id == selectId);
    }
}
