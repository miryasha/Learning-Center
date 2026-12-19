using System.Collections.ObjectModel;
using System.Globalization;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Shared.UI.Dialogs;
using ClinicSuite.Shared.UI.Messages;
using ClinicSuite.Shared.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ClinicSuite.Modules.Scheduling.Calendar;

/// <summary>One day's appointments for the whole clinic, in local time.</summary>
public partial class CalendarViewModel(ISchedulingApi scheduling, INavigationService navigation, IDialogService dialogs, TimeProvider clock)
    : ObservableObject, INavigationAware
{
    private readonly TimeProvider _clock = clock;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DayTitle))]
    private DateTime _day = clock.GetLocalNow().Date;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CompleteCommand), nameof(CancelAppointmentCommand), nameof(OpenPatientChartCommand))]
    private AppointmentDto? _selected;

    [ObservableProperty]
    private string _summary = "";

    [ObservableProperty]
    private string? _error;

    public ObservableCollection<AppointmentDto> Appointments { get; } = [];

    public string DayTitle => Day.ToString("D", CultureInfo.CurrentCulture);

    public Task OnNavigatedToAsync(object? parameter)
    {
        if (parameter is DateTime day)
        {
            Day = day.Date;
        }
        return LoadCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task LoadAsync(CancellationToken ct)
    {
        Error = null;
        try
        {
            // The local day, from midnight to midnight, sent to the server in UTC.
            var fromUtc = Day.Date.ToUniversalTime();
            var toUtc = Day.Date.AddDays(1).ToUniversalTime();
            var appointments = await scheduling.ListAsync(fromUtc, toUtc, ct);
            Appointments.Clear();
            foreach (var appointment in appointments)
            {
                Appointments.Add(appointment);
            }
            var booked = appointments.Count(a => a.Status != AppointmentStatus.Cancelled);
            Summary = booked == 1 ? "1 appointment" : $"{booked} appointments";
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private Task PreviousDayAsync() => ShowDayAsync(Day.AddDays(-1));

    [RelayCommand]
    private Task NextDayAsync() => ShowDayAsync(Day.AddDays(1));

    [RelayCommand]
    private Task TodayAsync() => ShowDayAsync(_clock.GetLocalNow().Date);

    private Task ShowDayAsync(DateTime day)
    {
        Day = day;
        return LoadCommand.ExecuteAsync(null);
    }

    private bool IsBookedSelected() => Selected is { Status: AppointmentStatus.Booked };

    [RelayCommand(CanExecute = nameof(IsBookedSelected))]
    private async Task CompleteAsync(CancellationToken ct)
    {
        var appointment = Selected!;
        await ChangeAsync(() => scheduling.CompleteAsync(appointment.Id, ct), $"Marked {appointment.PatientName}'s appointment as completed.");
    }

    [RelayCommand(CanExecute = nameof(IsBookedSelected))]
    private async Task CancelAppointmentAsync(CancellationToken ct)
    {
        var appointment = Selected!;
        if (!dialogs.Confirm("Cancel appointment", $"Cancel {appointment.PatientName}'s appointment with {appointment.DoctorName}?"))
        {
            return;
        }
        await ChangeAsync(() => scheduling.CancelAsync(appointment.Id, ct), $"Cancelled {appointment.PatientName}'s appointment.");
    }

    private async Task ChangeAsync(Func<Task> change, string done)
    {
        Error = null;
        try
        {
            await change();
            WeakReferenceMessenger.Default.Send(new StatusMessage(done));
            await LoadCommand.ExecuteAsync(null);
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    private bool HasSelection() => Selected is not null;

    // Opens the Patients module's chart by route and id: Scheduling never references the Patients module.
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task OpenPatientChartAsync() => navigation.NavigateAsync(Routes.PatientChart, Selected!.PatientId);

    [RelayCommand]
    private Task NewBookingAsync() => navigation.NavigateAsync(Routes.Booking);
}
