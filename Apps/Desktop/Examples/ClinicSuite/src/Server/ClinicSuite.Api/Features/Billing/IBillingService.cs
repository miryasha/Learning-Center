using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.Api.Features.Billing;

public interface IBillingService
{
    Task<IReadOnlyList<InvoiceDto>> ListAsync(bool unpaidOnly, CancellationToken ct = default);
    Task<InvoiceDto?> FindAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDto>> BillableAppointmentsAsync(CancellationToken ct = default);

    /// <summary>Invoices a completed appointment. Throws BusinessRuleException when it cannot be invoiced.</summary>
    Task<InvoiceDto> CreateAsync(CreateInvoiceRequest request, CancellationToken ct = default);

    /// <summary>Records a payment; null if there is no such invoice. Throws when it is already paid.</summary>
    Task<InvoiceDto?> PayAsync(int id, RecordPaymentRequest request, CancellationToken ct = default);
}
