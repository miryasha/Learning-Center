using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Domain;
using ClinicSuite.Domain.Billing;

namespace ClinicSuite.Api.Features.Billing;

/// <summary>
/// The billing rules. "Today" comes from TimeProvider (module 04), never DateTime.Now, so a test can say
/// "it is March 3rd" and check which invoices are overdue.
/// </summary>
public sealed class BillingService(IBillingRepository billing, TimeProvider clock) : IBillingService
{
    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public async Task<IReadOnlyList<InvoiceDto>> ListAsync(bool unpaidOnly, CancellationToken ct = default)
    {
        var rows = await billing.ListAsync(unpaidOnly, ct);
        var today = Today;
        return rows.Select(row => row.ToDto(today)).ToList();
    }

    public async Task<InvoiceDto?> FindAsync(int id, CancellationToken ct = default) =>
        (await billing.FindRowAsync(id, ct))?.ToDto(Today);

    public Task<IReadOnlyList<AppointmentDto>> BillableAppointmentsAsync(CancellationToken ct = default) =>
        billing.BillableAppointmentsAsync(ct);

    public async Task<InvoiceDto> CreateAsync(CreateInvoiceRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var appointment = await billing.GetAppointmentAsync(request.AppointmentId, ct)
            ?? throw new BusinessRuleException("That appointment does not exist.");
        if (await billing.HasInvoiceAsync(appointment.Id, ct))
        {
            throw new BusinessRuleException("This appointment already has an invoice.");
        }

        var invoice = Invoice.Issue(appointment, request.Amount, Today);
        billing.Add(invoice);
        await billing.SaveAsync(ct);
        return await FindAsync(invoice.Id, ct) ?? throw new InvalidOperationException("The invoice was saved but cannot be read back.");
    }

    public async Task<InvoiceDto?> PayAsync(int id, RecordPaymentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var invoice = await billing.GetForUpdateAsync(id, ct);
        if (invoice is null)
        {
            return null;
        }
        invoice.Pay(BillingMapping.ToDomain(request.Method), clock.GetUtcNow().UtcDateTime);
        await billing.SaveAsync(ct);
        return await FindAsync(id, ct);
    }
}
