using ClinicSuite.Contracts.Patients;
using ClinicSuite.Modules.Patients.Chart;
using ClinicSuite.Modules.Patients.Tests.Fakes;
using ClinicSuite.Shared.UI.Navigation;

namespace ClinicSuite.Modules.Patients.Tests;

public sealed class PatientChartViewModelTests
{
    private readonly FakePatientsApi _patients = new();
    private readonly FakeSchedulingApi _scheduling = new();
    private readonly FakeNavigationService _navigation = new();

    private PatientChartViewModel NewViewModel() => new(_patients, _scheduling, _navigation);

    [Fact]
    public async Task Opening_with_an_id_shows_the_patient_and_their_history_newest_first()
    {
        var ana = _patients.Add("Ana", "Lopez");
        _scheduling.AddAppointment(ana.Id, new DateTime(2031, 1, 6, 9, 0, 0, DateTimeKind.Utc));
        _scheduling.AddAppointment(ana.Id, new DateTime(2031, 3, 2, 9, 0, 0, DateTimeKind.Utc));
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(ana.Id);

        Assert.Equal("Ana Lopez", vm.Title);
        Assert.Equal("555-0100", vm.Phone);
        Assert.Equal([3, 1], vm.History.Select(a => a.StartUtc.Month));
    }

    [Fact]
    public async Task A_patient_that_no_longer_exists_says_so()
    {
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(42);

        Assert.Equal("This patient no longer exists. Go back and search again.", vm.Error);
        Assert.False(vm.BookAppointmentCommand.CanExecute(null));
    }

    [Fact]
    public async Task Save_contact_is_off_until_the_phone_changes()
    {
        var ana = _patients.Add("Ana", "Lopez");
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(ana.Id);
        Assert.False(vm.SaveContactCommand.CanExecute(null));

        vm.Phone = "555-0199";

        Assert.True(vm.SaveContactCommand.CanExecute(null));
    }

    [Fact]
    public async Task Saving_a_new_phone_sends_the_version_that_was_loaded()
    {
        var ana = _patients.Add("Ana", "Lopez");
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(ana.Id);

        vm.Phone = " 555-0199 ";
        await vm.SaveContactCommand.ExecuteAsync(null);

        Assert.Equal(new UpdatePatientContactRequest("555-0199", "v1"), Assert.Single(_patients.ContactChanges));
        Assert.Equal("Saved.", vm.Message);
        Assert.Equal("555-0199", vm.Patient!.Phone);
    }

    [Fact]
    public async Task A_change_made_by_someone_else_in_between_is_refused_and_a_reload_fixes_it()
    {
        var ana = _patients.Add("Ana", "Lopez");
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(ana.Id);
        _patients.ChangedByAnotherUser(ana.Id);

        vm.Phone = "555-0199";
        await vm.SaveContactCommand.ExecuteAsync(null);

        Assert.Equal("Someone else changed this patient after you opened it. Reload the patient, then make your change again.", vm.Error);
        Assert.Empty(_patients.ContactChanges);

        await vm.ReloadCommand.ExecuteAsync(null);
        vm.Phone = "555-0199";
        await vm.SaveContactCommand.ExecuteAsync(null);

        Assert.Null(vm.Error);
        Assert.Single(_patients.ContactChanges);
    }

    [Fact]
    public async Task Book_appointment_opens_the_booking_screen_for_this_patient()
    {
        var ana = _patients.Add("Ana", "Lopez");
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(ana.Id);

        await vm.BookAppointmentCommand.ExecuteAsync(null);

        // A route and an id: the Patients module does not reference the Scheduling module.
        Assert.Equal(Routes.Booking, _navigation.LastRoute);
        Assert.Equal(ana.Id, _navigation.LastParameter);
    }
}
