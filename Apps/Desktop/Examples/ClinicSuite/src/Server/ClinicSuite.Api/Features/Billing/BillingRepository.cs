using ClinicSuite.Api.Features.Scheduling;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Data;
using ClinicSuite.Domain;
using ClinicSuite.Domain.Billing;
using ClinicSuite.Domain.Scheduling;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ClinicSuite.Api.Features.Billing;

/// <summary>
/// EF Core for writes; Dapper for the invoice list, a read-only query that is clearer as plain SQL (module 11: use
/// Dapper, or EF Core's SqlQuery, inside the same repository for the few queries where SQL is clearly better).
/// Both use parameters: no value is ever pasted into the SQL text.
/// </summary>
public sealed class BillingRepository(ClinicDbContext db) : IBillingRepository
{
    private const string InvoiceSelect = """
        SELECT i.Id, i.Number, i.AppointmentId, i.PatientId, p.FirstName + ' ' + p.LastName AS PatientName,
               i.Amount, i.IssuedOn, i.DueOn, i.PaidAtUtc, i.PaidWith
        FROM Invoices AS i
        JOIN Patients AS p ON p.Id = i.PatientId
        """;

    public async Task<IReadOnlyList<InvoiceRow>> ListAsync(bool unpaidOnly, CancellationToken ct = default)
    {
        var sql = InvoiceSelect + "\nWHERE @UnpaidOnly = 0 OR i.PaidAtUtc IS NULL\nORDER BY i.Number DESC";
        var rows = await db.Database.GetDbConnection().QueryAsync<InvoiceRow>(
            new CommandDefinition(sql, new { UnpaidOnly = unpaidOnly }, cancellationToken: ct));
        return rows.AsList();
    }

    public Task<InvoiceRow?> FindRowAsync(int id, CancellationToken ct = default) =>
        db.Database.GetDbConnection().QuerySingleOrDefaultAsync<InvoiceRow?>(
            new CommandDefinition(InvoiceSelect + "\nWHERE i.Id = @Id", new { Id = id }, cancellationToken: ct));

    public async Task<IReadOnlyList<AppointmentDto>> BillableAppointmentsAsync(CancellationToken ct = default) =>
        await db.AppointmentRows(a => a.Status == Domain.Scheduling.AppointmentStatus.Completed && !db.Invoices.Any(i => i.AppointmentId == a.Id))
            .ToListAsync(ct);

    public Task<Appointment?> GetAppointmentAsync(int appointmentId, CancellationToken ct = default) =>
        db.Appointments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == appointmentId, ct);

    public Task<bool> HasInvoiceAsync(int appointmentId, CancellationToken ct = default) =>
        db.Invoices.AnyAsync(i => i.AppointmentId == appointmentId, ct);

    public Task<Invoice?> GetForUpdateAsync(int id, CancellationToken ct = default) =>
        db.Invoices.SingleOrDefaultAsync(i => i.Id == id, ct);

    public void Add(Invoice invoice) => db.Invoices.Add(invoice);

    public async Task SaveAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The unique index on AppointmentId: someone invoiced the same appointment a moment earlier.
            throw new BusinessRuleException("This appointment already has an invoice.", ex);
        }
    }
}
