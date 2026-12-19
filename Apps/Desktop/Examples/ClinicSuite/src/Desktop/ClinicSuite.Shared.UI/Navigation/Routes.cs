namespace ClinicSuite.Shared.UI.Navigation;

/// <summary>
/// The names of the screens, like URLs. Scheduling opens a patient's chart by asking for <see cref="PatientChart"/> with a
/// patient id: it never references the Patients module, so the teams can change their modules independently.
/// </summary>
public static class Routes
{
    public const string PatientSearch = "patients/search";
    public const string PatientRegistration = "patients/register";
    public const string PatientChart = "patients/chart";
    public const string Calendar = "scheduling/calendar";
    public const string Booking = "scheduling/booking";
    public const string Invoices = "billing/invoices";
    public const string Payment = "billing/payment";
}
