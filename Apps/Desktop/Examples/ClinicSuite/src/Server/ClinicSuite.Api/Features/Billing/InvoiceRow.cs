namespace ClinicSuite.Api.Features.Billing;

/// <summary>One row of the invoice list query (Dapper maps the columns to this constructor by name).</summary>
public sealed record InvoiceRow(
    int Id,
    int Number,
    int AppointmentId,
    int PatientId,
    string PatientName,
    decimal Amount,
    DateTime IssuedOn,
    DateTime DueOn,
    DateTime? PaidAtUtc,
    string? PaidWith);
