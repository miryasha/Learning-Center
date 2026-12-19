using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Modules.Scheduling.Calendar;
using ClinicSuite.Modules.Scheduling.Tests.Fakes;
using ClinicSuite.Shared.UI.Navigation;
using Microsoft.Extensions.Time.Testing;

namespace ClinicSuite.Modules.Scheduling.Tests;

public sealed class CalendarViewModelTests
{
    private static readonly DateTime Today = new(2031, 2, 12);

    private readonly FakeSchedulingApi _api = new();
    private readonly FakeNavigationService _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(Today.AddHours(10), TimeSpan.Zero));

    private CalendarViewModel NewViewModel() => new(_api, _navigation, _dialogs, _clock);

    /// <summary>A time on this computer's clock, as the server stores it (UTC).</summary>
    private static DateTime LocalToUtc(DateTime day, int hour) => DateTime.SpecifyKind(day.AddHours(hour), DateTimeKind.Local).ToUniversalTime();

    [Fact]
    public async Task It_opens_on_today_and_asks_the_server_for_the_whole_local_day_in_utc()
    {
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(null);

        Assert.Equal(Today, vm.Day);
        var (fromUtc, toUtc) = Assert.Single(_api.Listed);
        Assert.Equal(DateTimeKind.Utc, fromUtc.Kind);
        Assert.Equal(Today, fromUtc.ToLocalTime());
        Assert.Equal(Today.AddDays(1), toUtc.ToLocalTime());
    }

    [Fact]
    public async Task The_summary_counts_every_appointment_that_was_not_cancelled()
    {
        _api.Add(LocalToUtc(Today, 9));
        _api.Add(LocalToUtc(Today, 10), AppointmentStatus.Completed);
        _api.Add(LocalToUtc(Today, 11), AppointmentStatus.Cancelled);
        _api.Add(LocalToUtc(Today.AddDays(1), 9));
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(null);

        Assert.Equal(3, vm.Appointments.Count);
        Assert.Equal("2 appointments", vm.Summary);
    }

    [Fact]
    public async Task Next_previous_and_today_move_the_day_and_reload()
    {
        var vm = NewViewModel();

        await vm.NextDayCommand.ExecuteAsync(null);
        Assert.Equal(Today.AddDays(1), vm.Day);

        await vm.PreviousDayCommand.ExecuteAsync(null);
        await vm.PreviousDayCommand.ExecuteAsync(null);
        Assert.Equal(Today.AddDays(-1), vm.Day);

        await vm.TodayCommand.ExecuteAsync(null);
        Assert.Equal(Today, vm.Day);
        Assert.Equal(4, _api.Listed.Count);
    }

    [Fact]
    public async Task Opened_with_a_day_it_shows_that_day()
    {
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(new DateTime(2031, 2, 20, 16, 0, 0));

        Assert.Equal(new DateTime(2031, 2, 20), vm.Day);
    }

    [Fact]
    public async Task Complete_is_offered_only_for_a_booked_appointment()
    {
        var done = _api.Add(LocalToUtc(Today, 9), AppointmentStatus.Completed);
        var booked = _api.Add(LocalToUtc(Today, 10));
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);

        vm.Selected = vm.Appointments.Single(a => a.Id == done.Id);
        Assert.False(vm.CompleteCommand.CanExecute(null));
        Assert.False(vm.CancelAppointmentCommand.CanExecute(null));

        vm.Selected = vm.Appointments.Single(a => a.Id == booked.Id);
        Assert.True(vm.CompleteCommand.CanExecute(null));
        await vm.CompleteCommand.ExecuteAsync(null);

        Assert.Equal([booked.Id], _api.Completed);
        Assert.All(vm.Appointments, a => Assert.Equal(AppointmentStatus.Completed, a.Status));
    }

    [Fact]
    public async Task Cancel_asks_first_and_does_nothing_when_the_answer_is_no()
    {
        _api.Add(LocalToUtc(Today, 9));
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);
        vm.Selected = vm.Appointments[0];
        _dialogs.Answer = false;

        await vm.CancelAppointmentCommand.ExecuteAsync(null);

        Assert.Equal("Cancel Ana Lopez's appointment with Dr. Amara Okafor?", _dialogs.LastQuestion);
        Assert.Empty(_api.Cancelled);
    }

    [Fact]
    public async Task Cancel_with_yes_cancels_and_the_day_no_longer_counts_it()
    {
        _api.Add(LocalToUtc(Today, 9));
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);
        vm.Selected = vm.Appointments[0];

        await vm.CancelAppointmentCommand.ExecuteAsync(null);

        Assert.Single(_api.Cancelled);
        Assert.Equal("0 appointments", vm.Summary);
    }

    [Fact]
    public async Task Open_patient_chart_goes_to_the_patients_module_by_route()
    {
        _api.Add(LocalToUtc(Today, 9));
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);
        vm.Selected = vm.Appointments[0];

        await vm.OpenPatientChartCommand.ExecuteAsync(null);

        Assert.Equal(Routes.PatientChart, _navigation.LastRoute);
        Assert.Equal(vm.Selected.PatientId, _navigation.LastParameter);
    }

    [Fact]
    public async Task A_server_problem_is_shown_on_the_page()
    {
        _api.FailWith = new ApiException("Cannot reach the ClinicSuite server.");
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(null);

        Assert.Equal("Cannot reach the ClinicSuite server.", vm.Error);
    }
}
