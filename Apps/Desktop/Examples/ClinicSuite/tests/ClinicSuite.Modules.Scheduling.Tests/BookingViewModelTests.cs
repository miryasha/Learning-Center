using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Modules.Scheduling.Booking;
using ClinicSuite.Modules.Scheduling.Tests.Fakes;
using ClinicSuite.Shared.UI.Navigation;
using Microsoft.Extensions.Time.Testing;

namespace ClinicSuite.Modules.Scheduling.Tests;

public sealed class BookingViewModelTests
{
    private static readonly DateTime Today = new(2031, 2, 12);

    private readonly FakeSchedulingApi _scheduling = new();
    private readonly FakePatientsApi _patients = new();
    private readonly FakeNavigationService _navigation = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(Today.AddHours(10), TimeSpan.Zero));

    private BookingViewModel NewViewModel() => new(_scheduling, _patients, _navigation, _clock);

    [Fact]
    public async Task Opened_from_a_chart_it_loads_doctors_and_rooms_and_picks_that_patient()
    {
        var ana = _patients.Add("Ana", "Lopez");
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(ana.Id);

        Assert.Equal(2, vm.Doctors.Count);
        Assert.Equal(2, vm.Rooms.Count);
        Assert.Equal(ana, vm.SelectedPatient);
        Assert.Equal(Today, vm.Day);
    }

    [Fact]
    public async Task Book_stays_off_until_patient_doctor_room_and_time_are_chosen()
    {
        var ana = _patients.Add("Ana", "Lopez");
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(ana.Id);
        Assert.False(vm.BookCommand.CanExecute(null));

        vm.SelectedDoctor = FakeSchedulingApi.Okafor;
        vm.SelectedRoom = FakeSchedulingApi.Room1;
        Assert.False(vm.BookCommand.CanExecute(null));

        vm.SelectedStartTime = "16:00";
        Assert.True(vm.BookCommand.CanExecute(null));
    }

    [Fact]
    public async Task Booking_sends_the_local_time_in_utc_and_returns_to_that_day_in_the_calendar()
    {
        var ana = _patients.Add("Ana", "Lopez");
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(ana.Id);
        vm.SelectedDoctor = FakeSchedulingApi.Okafor;
        vm.SelectedRoom = FakeSchedulingApi.Room1;
        vm.SelectedStartTime = "16:00";
        vm.SelectedMinutes = 45;
        vm.Reason = "  Check-up ";

        await vm.BookCommand.ExecuteAsync(null);

        var sixteenLocal = DateTime.SpecifyKind(Today.AddHours(16), DateTimeKind.Local).ToUniversalTime();
        Assert.Equal(new BookAppointmentRequest(ana.Id, 1, 1, sixteenLocal, 45, "Check-up"), Assert.Single(_scheduling.Booked));
        Assert.Equal(Routes.Calendar, _navigation.LastRoute);
        Assert.Equal(Today, _navigation.LastParameter);
    }

    [Fact]
    public async Task A_double_booking_is_refused_with_the_servers_message_and_the_form_stays()
    {
        var ana = _patients.Add("Ana", "Lopez");
        _scheduling.Add(DateTime.SpecifyKind(Today.AddHours(16), DateTimeKind.Local).ToUniversalTime());
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(ana.Id);
        vm.SelectedDoctor = FakeSchedulingApi.Okafor;
        vm.SelectedRoom = FakeSchedulingApi.Room2;
        vm.SelectedStartTime = "16:15";

        await vm.BookCommand.ExecuteAsync(null);

        Assert.Equal("Dr. Amara Okafor already has an appointment at that time. Choose another time or another doctor.", vm.Error);
        Assert.Null(_navigation.LastRoute);
    }

    [Fact]
    public async Task Finding_patients_picks_the_only_match()
    {
        _patients.Add("Ana", "Lopez");
        _patients.Add("Ben", "Okoro");
        var vm = NewViewModel();

        vm.PatientQuery = " okoro ";
        await vm.FindPatientsCommand.ExecuteAsync(null);

        Assert.Equal("Ben Okoro", vm.SelectedPatient?.FullName);
    }

    [Fact]
    public async Task No_matching_patient_says_to_register_them_first()
    {
        var vm = NewViewModel();

        vm.PatientQuery = "nobody";
        await vm.FindPatientsCommand.ExecuteAsync(null);

        Assert.Null(vm.SelectedPatient);
        Assert.Equal("No patient matches that name. Register them in Patients first.", vm.Error);
    }

    [Fact]
    public void Start_times_run_every_quarter_hour_from_eight_to_a_quarter_to_six()
    {
        var vm = NewViewModel();

        Assert.Equal(40, vm.StartTimes.Count);
        Assert.Equal("08:00", vm.StartTimes[0]);
        Assert.Equal("08:15", vm.StartTimes[1]);
        Assert.Equal("17:45", vm.StartTimes[^1]);
    }
}
