using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.Modules.Billing.Tests;

/// <summary>Ready-made rows for the tests, so each test shows only what matters to it.</summary>
internal static class TestInvoices
{
    public static InvoiceDto Unpaid(int id = 5, string number = "INV-1001") =>
        new(id, number, 11, 7, "Ana Lopez", 85m, new DateOnly(2031, 2, 12), new DateOnly(2031, 3, 14), null, null, false);

    public static InvoiceDto Paid(int id = 6, string number = "INV-1002", PaymentMethod with = PaymentMethod.Card) =>
        Unpaid(id, number) with { PaidAtUtc = new DateTime(2031, 2, 13, 9, 0, 0, DateTimeKind.Utc), PaidWith = with };

    public static AppointmentDto CompletedAppointment(int id = 11) =>
        new(id, 7, "Ana Lopez", 1, "Dr. Amara Okafor", 1, "Room 1",
            new DateTime(2031, 2, 12, 15, 0, 0, DateTimeKind.Utc), new DateTime(2031, 2, 12, 15, 30, 0, DateTimeKind.Utc),
            "Check-up", AppointmentStatus.Completed);
}
