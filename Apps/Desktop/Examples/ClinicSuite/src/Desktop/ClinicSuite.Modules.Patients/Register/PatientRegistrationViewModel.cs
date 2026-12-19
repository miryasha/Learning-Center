using System.ComponentModel.DataAnnotations;
using System.Globalization;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Patients;
using ClinicSuite.Shared.UI.Messages;
using ClinicSuite.Shared.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ClinicSuite.Modules.Patients.Register;

/// <summary>
/// The registration form. ObservableValidator checks each field as it is typed (module 07), for fast feedback.
/// The server checks again (duplicates, real rules): the desktop never has the last word.
/// </summary>
public partial class PatientRegistrationViewModel : ObservableValidator
{
    public const string DateFormat = "yyyy-MM-dd";

    private readonly IPatientsApi _patients;
    private readonly INavigationService _navigation;

    public PatientRegistrationViewModel(IPatientsApi patients, INavigationService navigation)
    {
        _patients = patients;
        _navigation = navigation;
        ErrorsChanged += (_, _) =>
        {
            Problems = string.Join(Environment.NewLine, GetErrors().Select(e => e.ErrorMessage).Distinct());
            SaveCommand.NotifyCanExecuteChanged();
        };
    }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the first name.")]
    [MaxLength(100, ErrorMessage = "The first name can have at most 100 characters.")]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _firstName = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the last name.")]
    [MaxLength(100, ErrorMessage = "The last name can have at most 100 characters.")]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _lastName = "";

    /// <summary>Typed, not picked: reception staff type dates of birth faster than they click through a calendar.</summary>
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the date of birth.")]
    [CustomValidation(typeof(PatientRegistrationViewModel), nameof(ValidateDateOfBirth))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _dateOfBirthText = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [MaxLength(30, ErrorMessage = "A phone number can have at most 30 characters.")]
    private string _phone = "";

    /// <summary>The fields' problems, one per line, shown under the form.</summary>
    [ObservableProperty]
    private string _problems = "";

    /// <summary>The server's answer when it refused (for example: already registered).</summary>
    [ObservableProperty]
    private string? _error;

    public static ValidationResult? ValidateDateOfBirth(string text, ValidationContext context) =>
        string.IsNullOrWhiteSpace(text) || TryParseDate(text, out _)
            ? ValidationResult.Success
            : new ValidationResult($"Type the date of birth as {DateFormat}, for example 1990-04-12.");

    private bool CanSave() =>
        !HasErrors && !string.IsNullOrWhiteSpace(FirstName) && !string.IsNullOrWhiteSpace(LastName) && !string.IsNullOrWhiteSpace(DateOfBirthText);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync(CancellationToken ct)
    {
        Error = null;
        ValidateAllProperties();
        if (HasErrors || !TryParseDate(DateOfBirthText, out var dateOfBirth))
        {
            return;
        }
        try
        {
            var patient = await _patients.CreateAsync(
                new CreatePatientRequest(FirstName.Trim(), LastName.Trim(), dateOfBirth, Phone.Trim()), ct);
            WeakReferenceMessenger.Default.Send(new StatusMessage($"Registered {patient.FullName} as patient {patient.Id}."));
            await _navigation.NavigateAsync(Routes.PatientChart, patient.Id);
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private Task CancelAsync() => _navigation.NavigateAsync(Routes.PatientSearch);

    private static bool TryParseDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
