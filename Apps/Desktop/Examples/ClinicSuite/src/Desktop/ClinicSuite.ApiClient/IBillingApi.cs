using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.ApiClient;

/// <summary>The Billing endpoints. Every method throws <see cref="ApiException"/> with a message for the user.</summary>
public interface IBillingApi
{
    Task<IReadOnlyList<InvoiceDto>> ListAsync(bool unpaidOnly, CancellationToken ct = default);
    Task<InvoiceDto?> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDto>> BillableAppointmentsAsync(CancellationToken ct = default);
    Task<InvoiceDto> CreateAsync(CreateInvoiceRequest request, CancellationToken ct = default);
    Task<InvoiceDto> PayAsync(int invoiceId, RecordPaymentRequest request, CancellationToken ct = default);
}
