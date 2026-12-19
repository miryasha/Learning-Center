using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Domain.Billing;
using ClinicSuite.Domain.Scheduling;

namespace ClinicSuite.Api.Features.Billing;

public interface IBillingRepository
{
    Task<IReadOnlyList<InvoiceRow>> ListAsync(bool unpaidOnly, CancellationToken ct = default);
    Task<InvoiceRow?> FindRowAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDto>> BillableAppointmentsAsync(CancellationToken ct = default);
    Task<Appointment?> GetAppointmentAsync(int appointmentId, CancellationToken ct = default);
    Task<bool> HasInvoiceAsync(int appointmentId, CancellationToken ct = default);
    Task<Invoice?> GetForUpdateAsync(int id, CancellationToken ct = default);
    void Add(Invoice invoice);

    /// <summary>Saves. Throws BusinessRuleException if another invoice for the same appointment was saved first.</summary>
    Task SaveAsync(CancellationToken ct = default);
}
