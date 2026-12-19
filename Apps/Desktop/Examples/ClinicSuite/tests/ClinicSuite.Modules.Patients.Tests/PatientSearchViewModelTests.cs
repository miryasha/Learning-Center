using ClinicSuite.ApiClient;
using ClinicSuite.Modules.Patients.Search;
using ClinicSuite.Modules.Patients.Tests.Fakes;
using ClinicSuite.Shared.UI.Navigation;

namespace ClinicSuite.Modules.Patients.Tests;

public sealed class PatientSearchViewModelTests
{
    private readonly FakePatientsApi _api = new();
    private readonly FakeNavigationService _navigation = new();

    private PatientSearchViewModel NewViewModel() => new(_api, _navigation);

    [Fact]
    public async Task Opening_the_screen_lists_the_patients()
    {
        _api.Add("Ana", "Lopez");
        _api.Add("Ben", "Okoro");
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(null);

        Assert.Equal(2, vm.Results.Count);
        Assert.Equal("2 patients", vm.Summary);
        Assert.Null(vm.Error);
    }

    [Fact]
    public async Task Searching_by_part_of_a_name_shows_only_the_matches()
    {
        _api.Add("Ana", "Lopez");
        _api.Add("Ben", "Okoro");
        var vm = NewViewModel();

        vm.QueryText = "  lop ";
        await vm.SearchCommand.ExecuteAsync(null);

        Assert.Equal("Ana Lopez", Assert.Single(vm.Results).FullName);
        Assert.Equal("1 patient", vm.Summary);
    }

    [Fact]
    public async Task A_server_problem_is_shown_and_the_last_results_stay()
    {
        _api.Add("Ana", "Lopez");
        var vm = NewViewModel();
        await vm.SearchCommand.ExecuteAsync(null);

        _api.FailWith = new ApiException("Cannot reach the ClinicSuite server.");
        await vm.SearchCommand.ExecuteAsync(null);

        Assert.Equal("Cannot reach the ClinicSuite server.", vm.Error);
        Assert.Single(vm.Results);
    }

    [Fact]
    public async Task Open_chart_needs_a_selected_patient_and_opens_that_patients_chart()
    {
        var ana = _api.Add("Ana", "Lopez");
        var vm = NewViewModel();
        await vm.SearchCommand.ExecuteAsync(null);
        Assert.False(vm.OpenChartCommand.CanExecute(null));

        vm.Selected = vm.Results[0];
        Assert.True(vm.OpenChartCommand.CanExecute(null));
        await vm.OpenChartCommand.ExecuteAsync(null);

        Assert.Equal(Routes.PatientChart, _navigation.LastRoute);
        Assert.Equal(ana.Id, _navigation.LastParameter);
    }

    [Fact]
    public async Task New_patient_opens_the_registration_form()
    {
        var vm = NewViewModel();

        await vm.RegisterCommand.ExecuteAsync(null);

        Assert.Equal(Routes.PatientRegistration, _navigation.LastRoute);
    }
}
