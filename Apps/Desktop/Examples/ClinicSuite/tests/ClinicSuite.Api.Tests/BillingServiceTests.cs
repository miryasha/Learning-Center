using ClinicSuite.Api.Features.Billing;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Domain.Billing;
using ClinicSuite.Domain.Scheduling;
using Microsoft.Extensions.Time.Testing;

namespace ClinicSuite.Api.Tests;

/// <summary>
/// The overdue rule with a FakeTimeProvider (module 04): the test decides what day it is, so it never depends on when
/// it runs. A small fake repository keeps it fast; the endpoint tests cover the database.
/// </summary>
public class BillingServiceTests
{
    private static readonly DateOnly IssuedOn = new(2026, 11, 1);

    private sealed class OneInvoiceRepository(InvoiceRow row) : IBillingRepository
    {
        public Task<IReadOnlyList<InvoiceRow>> ListAsync(bool unpaidOnly, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<InvoiceRow>>([row]);
        public Task<InvoiceRow?> FindRowAsync(int id, CancellationToken ct = default) => Task.FromResult<InvoiceRow?>(row);
        public Task<IReadOnlyList<AppointmentDto>> BillableAppointmentsAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Appointment?> GetAppointmentAsync(int appointmentId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> HasInvoiceAsync(int appointmentId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Invoice?> GetForUpdateAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
        public void Add(Invoice invoice) => throw new NotSupportedException();
        public Task SaveAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static InvoiceRow Row(DateTime? paidAtUtc = null) => new(
        1, 1001, 1, 1, "Ana Lopez", 85m, IssuedOn.ToDateTime(TimeOnly.MinValue), IssuedOn.AddDays(30).ToDateTime(TimeOnly.MinValue),
        paidAtUtc, paidAtUtc is null ? null : "Card");

    private static FakeTimeProvider On(DateOnly day) =>
        new(new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero)) { };

    [Fact]
    public async Task An_unpaid_invoice_is_not_overdue_on_its_due_date()
    {
        var service = new BillingService(new OneInvoiceRepository(Row()), On(IssuedOn.AddDays(30)));

        var invoice = Assert.Single(await service.ListAsync(unpaidOnly: false));

        Assert.False(invoice.IsOverdue);
        Assert.Equal("INV-1001", invoice.Number);
    }

    [Fact]
    public async Task An_unpaid_invoice_is_overdue_the_day_after()
    {
        var clock = On(IssuedOn.AddDays(30));
        var service = new BillingService(new OneInvoiceRepository(Row()), clock);
        clock.Advance(TimeSpan.FromDays(1));

        Assert.True(Assert.Single(await service.ListAsync(unpaidOnly: false)).IsOverdue);
    }

    [Fact]
    public async Task A_paid_invoice_is_not_overdue()
    {
        var paid = new DateTime(2026, 11, 2, 10, 0, 0, DateTimeKind.Unspecified);
        var service = new BillingService(new OneInvoiceRepository(Row(paid)), On(IssuedOn.AddDays(90)));

        var invoice = Assert.Single(await service.ListAsync(unpaidOnly: false));

        Assert.False(invoice.IsOverdue);
        Assert.Equal(DateTimeKind.Utc, invoice.PaidAtUtc!.Value.Kind);
    }
}
