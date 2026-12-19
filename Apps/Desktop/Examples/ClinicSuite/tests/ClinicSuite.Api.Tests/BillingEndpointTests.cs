using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.Api.Tests;

[Collection(ApiTestGroup.Name)]
public class BillingEndpointTests(ClinicApiFactory api)
{
    private async Task<AppointmentDto> CompletedAppointmentAsync()
    {
        var patient = await api.Patients().CreateAsync(TestData.NewPatient());
        var scheduling = api.Scheduling();
        var booked = await scheduling.BookAsync(TestData.Booking(patient.Id, TestData.NewDay()));
        await scheduling.CompleteAsync(booked.Id);
        return booked;
    }

    [Fact]
    public async Task A_completed_appointment_is_billable_until_it_is_invoiced()
    {
        var billing = api.Billing();
        var appointment = await CompletedAppointmentAsync();
        Assert.Contains(await billing.BillableAppointmentsAsync(), a => a.Id == appointment.Id);

        var invoice = await billing.CreateAsync(new CreateInvoiceRequest(appointment.Id, 85.50m));

        Assert.Matches("^INV-[0-9]{4,}$", invoice.Number);
        Assert.Equal(85.50m, invoice.Amount);
        Assert.Equal(invoice.IssuedOn.AddDays(30), invoice.DueOn);
        Assert.DoesNotContain(await billing.BillableAppointmentsAsync(), a => a.Id == appointment.Id);
    }

    [Fact]
    public async Task Invoice_numbers_increase()
    {
        var billing = api.Billing();
        var first = await billing.CreateAsync(new CreateInvoiceRequest((await CompletedAppointmentAsync()).Id, 10m));
        var second = await billing.CreateAsync(new CreateInvoiceRequest((await CompletedAppointmentAsync()).Id, 10m));

        Assert.True(int.Parse(second.Number[4..], System.Globalization.CultureInfo.InvariantCulture)
                    > int.Parse(first.Number[4..], System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task A_booked_appointment_cannot_be_invoiced()
    {
        var patient = await api.Patients().CreateAsync(TestData.NewPatient());
        var booked = await api.Scheduling().BookAsync(TestData.Booking(patient.Id, TestData.NewDay()));

        var ex = await Assert.ThrowsAsync<ApiException>(() => api.Billing().CreateAsync(new CreateInvoiceRequest(booked.Id, 85m)));

        Assert.Equal("Only a completed appointment can be invoiced.", ex.Message);
    }

    [Fact]
    public async Task An_appointment_gets_one_invoice()
    {
        var billing = api.Billing();
        var appointment = await CompletedAppointmentAsync();
        await billing.CreateAsync(new CreateInvoiceRequest(appointment.Id, 85m));

        var ex = await Assert.ThrowsAsync<ApiException>(() => billing.CreateAsync(new CreateInvoiceRequest(appointment.Id, 85m)));

        Assert.Equal("This appointment already has an invoice.", ex.Message);
    }

    [Fact]
    public async Task An_invoice_cannot_be_paid_twice()
    {
        var billing = api.Billing();
        var invoice = await billing.CreateAsync(new CreateInvoiceRequest((await CompletedAppointmentAsync()).Id, 85m));
        var paid = await billing.PayAsync(invoice.Id, new RecordPaymentRequest(PaymentMethod.Card));
        Assert.True(paid.IsPaid);
        Assert.Equal(PaymentMethod.Card, paid.PaidWith);

        var ex = await Assert.ThrowsAsync<ApiException>(() => billing.PayAsync(invoice.Id, new RecordPaymentRequest(PaymentMethod.Cash)));

        Assert.True(ex.IsRuleBroken);
        Assert.Equal($"Invoice {invoice.Number} is already paid.", ex.Message);
    }

    [Fact]
    public async Task Unpaid_only_leaves_out_paid_invoices()
    {
        var billing = api.Billing();
        var unpaid = await billing.CreateAsync(new CreateInvoiceRequest((await CompletedAppointmentAsync()).Id, 20m));
        var paid = await billing.CreateAsync(new CreateInvoiceRequest((await CompletedAppointmentAsync()).Id, 30m));
        await billing.PayAsync(paid.Id, new RecordPaymentRequest(PaymentMethod.Cash));

        var list = await billing.ListAsync(unpaidOnly: true);

        Assert.Contains(list, i => i.Id == unpaid.Id);
        Assert.DoesNotContain(list, i => i.Id == paid.Id);
    }
}
