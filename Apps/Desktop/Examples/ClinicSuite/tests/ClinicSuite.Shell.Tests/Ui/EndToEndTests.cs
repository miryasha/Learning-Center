namespace ClinicSuite.Shell.Tests.Ui;

/// <summary>
/// The whole system, as the clinic meets it: a fresh SQL Server database, the real API with Windows sign-in, the real
/// desktop app. One receptionist's morning, from registering a patient to taking the payment. If a step fails, a
/// screenshot and the API's log are in the test's folder and the path is in the failure message.
/// </summary>
[Trait("Category", "UI")]
public sealed class EndToEndTests : IAsyncLifetime
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ClinicSuite.UiTests", Guid.NewGuid().ToString("N"));
    private TestDatabase _database = null!;
    private bool _keepFolder;

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_folder);
        _database = await TestDatabase.CreateAsync();
    }

    public async Task DisposeAsync()
    {
        await _database.DeleteAsync();
        if (_keepFolder)
        {
            return;   // a test failed: its screenshot and the API's log stay for whoever reads the failure
        }
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Left behind on purpose if a process still holds a file; it is in %TEMP%.
        }
    }

    [Fact]
    public async Task A_receptionist_registers_books_completes_and_bills_a_visit()
    {
        using var api = await ApiServer.StartAsync(_database.ConnectionString, ApiServer.FreePort(), _folder);
        using var app = new ShellSession(_folder, api.BaseUrl);
        try
        {
            // Signed in with Windows, no password; the first module (Patients) opens.
            Assert.StartsWith("ClinicSuite ", app.Window.Title, StringComparison.Ordinal);
            app.WaitForTextStartingWith("SignedInAs", "Signed in as ");
            app.WaitForText("SearchSummary", "0 patients");

            // Register a patient. Save stays off until the form is usable; then the new chart opens.
            app.Click("NewPatient");
            Assert.False(app.IsEnabled("SavePatient"));
            app.Type("FirstName", "Ana");
            app.Type("LastName", "Lopez");
            app.Type("DateOfBirth", "1990-04-12");
            app.Type("Phone", "555-0100");
            app.Snap("01-register-patient");
            app.Click("SavePatient");
            app.WaitForText("ChartTitle", "Ana Lopez");
            app.WaitForTextStartingWith("Status", "Registered Ana Lopez as patient ");

            // The same person twice: the server refuses, with its own words, and the form stays.
            app.Click("MenuPatients");
            app.Click("NewPatient");
            app.Type("FirstName", "Ana");
            app.Type("LastName", "Lopez");
            app.Type("DateOfBirth", "1990-04-12");
            app.Click("SavePatient");
            app.WaitForText("RegistrationError", "Ana Lopez, born 1990-04-12, is already registered. Search for them instead.");
            app.Snap("02-duplicate-refused");
            app.Click("CancelRegistration");

            // A second patient, for the double-booking check below.
            app.Click("NewPatient");
            app.Type("FirstName", "Ben");
            app.Type("LastName", "Okoro");
            app.Type("DateOfBirth", "1984-11-02");
            app.Click("SavePatient");
            app.WaitForText("ChartTitle", "Ben Okoro");

            // Find Ana, open her chart, book her: the Patients module opens Scheduling's booking screen by route.
            app.Click("MenuPatients");
            app.Type("SearchText", "lop");
            app.Click("Search");
            app.WaitForText("SearchSummary", "1 patient");
            app.SelectRowWith("PatientsGrid", "Lopez");   // the grid shows last and first name in two columns
            app.Click("OpenChart");
            app.WaitForText("ChartTitle", "Ana Lopez");
            app.Snap("03-patient-chart");
            app.Click("BookAppointment");
            app.Choose("Doctor", "Dr. Amara Okafor");
            app.Choose("Room", "Room 1");
            app.Choose("StartTime", "16:00");
            app.Type("Reason", "Check-up");
            app.Snap("04-booking");
            app.Click("Book");
            app.WaitForText("CalendarSummary", "1 appointment");

            // Ben, same doctor, same time: the server's no-double-booking rule refuses. Another doctor is fine.
            app.Click("MenuPatients");
            app.Type("SearchText", "okoro");
            app.Click("Search");
            app.WaitForText("SearchSummary", "1 patient");
            app.SelectRowWith("PatientsGrid", "Okoro");
            app.Click("OpenChart");
            app.WaitForText("ChartTitle", "Ben Okoro");
            app.Click("BookAppointment");
            app.Choose("Doctor", "Dr. Amara Okafor");
            app.Choose("Room", "Room 2");
            app.Choose("StartTime", "16:00");
            app.Click("Book");
            app.WaitForText("BookingError", "Dr. Amara Okafor already has an appointment at that time. Choose another time or another doctor.");
            app.Snap("05-double-booking-refused");
            app.Choose("Doctor", "Dr. Lukas Weber");
            app.Click("Book");
            app.WaitForText("CalendarSummary", "2 appointments");

            // The visit happens: mark Ana's appointment completed.
            app.SelectRowWith("CalendarGrid", "Ana Lopez");
            app.Click("CompleteAppointment");
            app.WaitForText("Status", "Marked Ana Lopez's appointment as completed.");
            app.Snap("06-calendar");

            // Billing: the completed visit is waiting for an invoice. The number comes from the database.
            app.Click("MenuBilling");
            app.SelectRowWith("BillableGrid", "Ana Lopez");
            app.Type("Amount", "85");
            app.Click("CreateInvoice");
            app.WaitForTextStartingWith("InvoicesMessage", "Created INV-1001 for Ana Lopez: ");
            app.Snap("07-invoice-created");

            // Take the payment.
            app.SelectRowWith("InvoicesGrid", "INV-1001");
            app.Click("RecordPayment");
            app.WaitForText("PaymentTitle", "Payment for INV-1001");
            app.Choose("PaymentMethod", "Cash");
            app.Click("Pay");
            app.WaitForText("PaymentMessage", "INV-1001 is paid (cash).");
            Assert.False(app.IsEnabled("Pay"));
            app.Snap("08-payment-recorded");

            app.CloseAndWait();
        }
        catch (Exception ex)
        {
            _keepFolder = true;
            var picture = app.Screenshot("failure");
            throw new Xunit.Sdk.XunitException($"{ex.Message}{Environment.NewLine}Screenshot: {picture}{Environment.NewLine}API log: {Path.Combine(_folder, "api.log")}", ex);
        }
    }

    [Fact]
    public async Task When_the_server_is_down_the_app_says_so_and_retry_connects_once_it_is_up()
    {
        var port = ApiServer.FreePort();
        using var app = new ShellSession(_folder, new Uri($"http://127.0.0.1:{port}/"));
        try
        {
            app.WaitForTextStartingWith("ServerProblem", "Cannot reach the ClinicSuite server at ");
            app.WaitForText("SignedInAs", "Not connected");
            app.Snap("09-server-down");

            using var api = await ApiServer.StartAsync(_database.ConnectionString, port, _folder);
            app.Click("Retry");
            app.WaitForTextStartingWith("SignedInAs", "Signed in as ");
            app.WaitUntilGone("ServerProblem");
            app.WaitForText("SearchSummary", "0 patients");

            app.CloseAndWait();
        }
        catch (Exception ex)
        {
            _keepFolder = true;
            var picture = app.Screenshot("failure");
            throw new Xunit.Sdk.XunitException($"{ex.Message}{Environment.NewLine}Screenshot: {picture}{Environment.NewLine}API log: {Path.Combine(_folder, "api.log")}", ex);
        }
    }
}
