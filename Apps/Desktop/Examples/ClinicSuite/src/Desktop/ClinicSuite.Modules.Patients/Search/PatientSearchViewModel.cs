using System.Collections.ObjectModel;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Patients;
using ClinicSuite.Shared.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClinicSuite.Modules.Patients.Search;

/// <summary>The search screen's controller: query text, results, and SearchCommand calling the PatientsApi.</summary>
public partial class PatientSearchViewModel(IPatientsApi patients, INavigationService navigation) : ObservableObject, INavigationAware
{
    [ObservableProperty]
    private string _queryText = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenChartCommand))]
    private PatientDto? _selected;

    [ObservableProperty]
    private string _summary = "";

    [ObservableProperty]
    private string? _error;

    public ObservableCollection<PatientDto> Results { get; } = [];

    public Task OnNavigatedToAsync(object? parameter) => SearchCommand.ExecuteAsync(null);

    [RelayCommand]
    private async Task SearchAsync(CancellationToken ct)
    {
        Error = null;
        try
        {
            var found = await patients.SearchAsync(QueryText.Trim(), ct);
            Results.Clear();
            foreach (var patient in found)
            {
                Results.Add(patient);
            }
            Summary = found.Count == 1 ? "1 patient" : $"{found.Count} patients";
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    private bool CanOpenChart() => Selected is not null;

    [RelayCommand(CanExecute = nameof(CanOpenChart))]
    private Task OpenChartAsync() => navigation.NavigateAsync(Routes.PatientChart, Selected!.Id);

    [RelayCommand]
    private Task RegisterAsync() => navigation.NavigateAsync(Routes.PatientRegistration);
}
