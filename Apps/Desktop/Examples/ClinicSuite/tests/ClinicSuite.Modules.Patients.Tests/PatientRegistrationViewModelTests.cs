using ClinicSuite.Contracts.Patients;
using ClinicSuite.Modules.Patients.Register;
using ClinicSuite.Modules.Patients.Tests.Fakes;
using ClinicSuite.Shared.UI.Navigation;

namespace ClinicSuite.Modules.Patients.Tests;

public sealed class PatientRegistrationViewModelTests
{
    private readonly FakePatientsApi _api = new();
    private readonly FakeNavigationService _navigation = new();

    private PatientRegistrationViewModel NewViewModel() => new(_api, _navigation);

    [Fact]
    public void Save_stays_off_until_both_names_and_the_date_of_birth_are_typed()
    {
        var vm = NewViewModel();
        Assert.False(vm.SaveCommand.CanExecute(null));

        vm.FirstName = "Ana";
        vm.LastName = "Lopez";
        Assert.False(vm.SaveCommand.CanExecute(null));

        vm.DateOfBirthText = "1990-04-12";
        Assert.True(vm.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void A_date_typed_another_way_explains_the_expected_format()
    {
        var vm = NewViewModel();
        vm.FirstName = "Ana";
        vm.LastName = "Lopez";

        vm.DateOfBirthText = "12/04/1990";

        Assert.Contains("Type the date of birth as yyyy-MM-dd, for example 1990-04-12.", vm.Problems, StringComparison.Ordinal);
        Assert.False(vm.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void A_name_that_is_too_long_is_explained_as_it_is_typed()
    {
        var vm = NewViewModel();

        vm.FirstName = new string('a', 101);

        Assert.Contains("The first name can have at most 100 characters.", vm.Problems, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Saving_sends_the_trimmed_form_and_opens_the_new_patients_chart()
    {
        var vm = NewViewModel();
        vm.FirstName = "  Ana ";
        vm.LastName = " Lopez";
        vm.DateOfBirthText = "1990-04-12 ";
        vm.Phone = " 555-0100 ";

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal(new CreatePatientRequest("Ana", "Lopez", new DateOnly(1990, 4, 12), "555-0100"), Assert.Single(_api.Created));
        Assert.Equal(Routes.PatientChart, _navigation.LastRoute);
        Assert.Equal(1, _navigation.LastParameter);
        Assert.Null(vm.Error);
    }

    [Fact]
    public async Task A_duplicate_is_refused_with_the_servers_message_and_the_form_stays_open()
    {
        _api.Add("Ana", "Lopez", born: new DateOnly(1990, 4, 12));
        var vm = NewViewModel();
        vm.FirstName = "Ana";
        vm.LastName = "Lopez";
        vm.DateOfBirthText = "1990-04-12";

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Ana Lopez, born 1990-04-12, is already registered. Search for them instead.", vm.Error);
        Assert.Null(_navigation.LastRoute);
    }

    [Fact]
    public async Task Cancel_goes_back_to_the_search()
    {
        var vm = NewViewModel();

        await vm.CancelCommand.ExecuteAsync(null);

        Assert.Equal(Routes.PatientSearch, _navigation.LastRoute);
    }
}
