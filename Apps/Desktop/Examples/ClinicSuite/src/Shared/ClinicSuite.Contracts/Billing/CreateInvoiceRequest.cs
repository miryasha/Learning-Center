using System.ComponentModel.DataAnnotations;

namespace ClinicSuite.Contracts.Billing;

/// <summary>Invoice a completed appointment: POST api/invoices.</summary>
/// <param name="AppointmentId">The completed appointment to bill.</param>
/// <param name="Amount">The amount, greater than 0, with at most two decimals.</param>
public sealed record CreateInvoiceRequest(int AppointmentId, [Range(0.01, 100000)] decimal Amount);
