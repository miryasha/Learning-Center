namespace ClinicSuite.Contracts.Billing;

/// <summary>An invoice, as the screens show it.</summary>
/// <param name="Id">The invoice's id.</param>
/// <param name="Number">The number people use: INV-1001.</param>
/// <param name="AppointmentId">The appointment it bills.</param>
/// <param name="PatientId">The patient.</param>
/// <param name="PatientName">The patient's full name.</param>
/// <param name="Amount">The amount due.</param>
/// <param name="IssuedOn">The day it was issued.</param>
/// <param name="DueOn">The day it must be paid by.</param>
/// <param name="PaidAtUtc">When it was paid, in UTC; null while unpaid.</param>
/// <param name="PaidWith">How it was paid; null while unpaid.</param>
/// <param name="IsOverdue">Unpaid after its due date, by the server's clock.</param>
public sealed record InvoiceDto(
    int Id,
    string Number,
    int AppointmentId,
    int PatientId,
    string PatientName,
    decimal Amount,
    DateOnly IssuedOn,
    DateOnly DueOn,
    DateTime? PaidAtUtc,
    PaymentMethod? PaidWith,
    bool IsOverdue)
{
    /// <summary>True once a payment was recorded.</summary>
    public bool IsPaid => PaidAtUtc is not null;
}
