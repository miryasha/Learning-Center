using System.Collections.ObjectModel;
using System.Globalization;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Patients;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Shared.UI.Messages;
using ClinicSuite.Shared.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ClinicSuite.Modules.Scheduling.Booking;

/// <summary>
/// The booking form. It checks only what makes the button usable; the real rule (no double-booking of a doctor or a
/// room) is on the server, which sees everyone's bookings. Its refusal comes back as a message for the user.
/// </summary>
public partial class BookingViewModel(ISchedulingApi scheduling, IPatientsApi patients, INavigationService navigation, TimeProvider clock)
    : ObservableObject, INavigationAware
{
    public const int FirstHour = 8;
    public const int LastHour = 18;

    [ObservableProperty]
    private string _patientQuery = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BookCommand))]
    private PatientDto? _selectedPatient;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BookCommand))]
    private DoctorDto? _selectedDoctor;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BookCommand))]
    private RoomDto? _selectedRoom;

    [ObservableProperty]
    private DateTime _day = clock.GetLocalNow().Date;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BookCommand))]
    private string? _selectedStartTime;

    [ObservableProperty]
    private int _selectedMinutes = 30;

    [ObservableProperty]
    private string _reason = "";

    [ObservableProperty]
    private string? _error;

    public ObservableCollection<PatientDto> Patients { get; } = [];
    public ObservableCollection<DoctorDto> Doctors { get; } = [];
    public ObservableCollection<RoomDto> Rooms { get; } = [];

    /// <summary>Every quarter hour from 08:00 to 17:45.</summary>
    public IReadOnlyList<string> StartTimes { get; } = Enumerable.Range(FirstHour * 4, (LastHour - FirstHour) * 4)
        .Select(q => new TimeOnly(q / 4, q % 4 * 15).ToString("HH:mm", CultureInfo.InvariantCulture))
        .ToList();

    public IReadOnlyList<int> Durations { get; } = [15, 30, 45, 60];

    /// <summary>Opened from a patient's chart, the parameter is that patient's id.</summary>
    public async Task OnNavigatedToAsync(object? parameter)
    {
        Error = null;
        try
        {
            Fill(Doctors, await scheduling.DoctorsAsync());
            Fill(Rooms, await scheduling.RoomsAsync());
            if (parameter is int patientId && await patients.GetAsync(patientId) is { } patient)
            {
                Fill(Patients, [patient]);
                SelectedPatient = patient;
            }
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private async Task FindPatientsAsync(CancellationToken ct)
    {
        Error = null;
        try
        {
            Fill(Patients, await patients.SearchAsync(PatientQuery.Trim(), ct));
            SelectedPatient = Patients.Count == 1 ? Patients[0] : null;
            if (Patients.Count == 0)
            {
                Error = "No patient matches that name. Register them in Patients first.";
            }
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    private bool CanBook() => SelectedPatient is not null && SelectedDoctor is not null && SelectedRoom is not null && SelectedStartTime is not null;

    [RelayCommand(CanExecute = nameof(CanBook))]
    private async Task BookAsync(CancellationToken ct)
    {
        Error = null;
        var time = TimeOnly.ParseExact(SelectedStartTime!, "HH:mm", CultureInfo.InvariantCulture);
        var startLocal = DateTime.SpecifyKind(Day.Date + time.ToTimeSpan(), DateTimeKind.Local);
        try
        {
            var booked = await scheduling.BookAsync(
                new BookAppointmentRequest(SelectedPatient!.Id, SelectedDoctor!.Id, SelectedRoom!.Id, startLocal.ToUniversalTime(), SelectedMinutes, Reason.Trim()),
                ct);
            WeakReferenceMessenger.Default.Send(new StatusMessage(
                $"Booked {booked.PatientName} with {booked.DoctorName} on {startLocal.ToString("g", CultureInfo.CurrentCulture)}."));
            await navigation.NavigateAsync(Routes.Calendar, Day.Date);
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private Task BackAsync() => navigation.NavigateAsync(Routes.Calendar);

    private static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
