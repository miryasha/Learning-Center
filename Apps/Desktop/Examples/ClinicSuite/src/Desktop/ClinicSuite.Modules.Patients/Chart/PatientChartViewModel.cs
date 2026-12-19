using System.Collections.ObjectModel;
using System.Globalization;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Patients;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Shared.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClinicSuite.Modules.Patients.Chart;

/// <summary>One patient's details and history. Opened with a patient id, from Patients or from Scheduling.</summary>
public partial class PatientChartViewModel(IPatientsApi patients, ISchedulingApi scheduling, INavigationService navigation)
    : ObservableObject, INavigationAware
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Details))]
    [NotifyCanExecuteChangedFor(nameof(SaveContactCommand), nameof(BookAppointmentCommand))]
    private PatientDto? _patient;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveContactCommand))]
    private string _phone = "";

    [ObservableProperty]
    private string? _message;

    [ObservableProperty]
    private string? _error;

    public ObservableCollection<AppointmentDto> History { get; } = [];

    public string Title => Patient?.FullName ?? "Patient";

    public string Details => Patient is null
        ? ""
        : string.Create(CultureInfo.CurrentCulture, $"Patient {Patient.Id} · born {Patient.DateOfBirth:d}");

    public Task OnNavigatedToAsync(object? parameter) =>
        parameter is int id ? LoadAsync(id) : Task.CompletedTask;

    public async Task LoadAsync(int id, CancellationToken ct = default)
    {
        Error = null;
        Message = null;
        try
        {
            Patient = await patients.GetAsync(id, ct);
            if (Patient is null)
            {
                Error = "This patient no longer exists. Go back and search again.";
                return;
            }
            Phone = Patient.Phone;
            var appointments = await scheduling.ListForPatientAsync(id, ct);
            History.Clear();
            foreach (var appointment in appointments.OrderByDescending(a => a.StartUtc))
            {
                History.Add(appointment);
            }
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    private bool CanSaveContact() => Patient is not null && Phone.Trim() != Patient.Phone;

    [RelayCommand(CanExecute = nameof(CanSaveContact))]
    private async Task SaveContactAsync(CancellationToken ct)
    {
        Error = null;
        Message = null;
        try
        {
            // Send back the version we loaded: if someone saved this patient since, the server answers 409 and we say so.
            Patient = await patients.UpdateContactAsync(Patient!.Id, new UpdatePatientContactRequest(Phone.Trim(), Patient.Version), ct);
            Phone = Patient.Phone;
            Message = "Saved.";
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private Task ReloadAsync(CancellationToken ct) => Patient is null ? Task.CompletedTask : LoadAsync(Patient.Id, ct);

    private bool HasPatient() => Patient is not null;

    [RelayCommand(CanExecute = nameof(HasPatient))]
    private Task BookAppointmentAsync() => navigation.NavigateAsync(Routes.Booking, Patient!.Id);

    [RelayCommand]
    private Task BackAsync() => navigation.NavigateAsync(Routes.PatientSearch);
}
