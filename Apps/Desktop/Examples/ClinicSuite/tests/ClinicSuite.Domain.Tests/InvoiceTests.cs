using ClinicSuite.Domain;
using ClinicSuite.Domain.Billing;
using ClinicSuite.Domain.Scheduling;

namespace ClinicSuite.Domain.Tests;

public class InvoiceTests
{
    private static readonly DateOnly IssuedOn = new(2026, 12, 18);
    private static readonly DateTime Nine = new(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);

    private static Appointment Completed()
    {
        var appointment = Appointment.Book(7, 1, 1, Nine, Nine.AddMinutes(30), "");
        appointment.Complete();
        return appointment;
    }

    [Fact]
    public void An_invoice_is_due_30_days_after_it_is_issued()
    {
        var invoice = Invoice.Issue(Completed(), 85m, IssuedOn);

        Assert.Equal(IssuedOn.AddDays(30), invoice.DueOn);
        Assert.Equal(7, invoice.PatientId);
        Assert.False(invoice.IsPaid);
    }

    [Fact]
    public void Only_a_completed_appointment_can_be_invoiced()
    {
        var booked = Appointment.Book(7, 1, 1, Nine, Nine.AddMinutes(30), "");

        var ex = Assert.Throws<BusinessRuleException>(() => Invoice.Issue(booked, 85m, IssuedOn));

        Assert.Equal("Only a completed appointment can be invoiced.", ex.Message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("100000.01")]
    [InlineData("10.005")]
    public void The_amount_must_be_positive_with_at_most_two_decimals(string amount)
    {
        Assert.Throws<BusinessRuleException>(() => Invoice.Issue(Completed(), decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), IssuedOn));
    }

    [Fact]
    public void An_invoice_cannot_be_paid_twice()
    {
        var invoice = Invoice.Issue(Completed(), 85m, IssuedOn);
        invoice.Pay(PaymentMethod.Card, Nine);

        var ex = Assert.Throws<BusinessRuleException>(() => invoice.Pay(PaymentMethod.Cash, Nine.AddHours(1)));

        Assert.Contains("already paid", ex.Message, StringComparison.Ordinal);
        Assert.Equal(PaymentMethod.Card, invoice.PaidWith);
    }

    [Fact]
    public void An_unpaid_invoice_is_overdue_the_day_after_it_is_due()
    {
        var invoice = Invoice.Issue(Completed(), 85m, IssuedOn);

        Assert.False(invoice.IsOverdue(invoice.DueOn));
        Assert.True(invoice.IsOverdue(invoice.DueOn.AddDays(1)));
    }

    [Fact]
    public void A_paid_invoice_is_never_overdue()
    {
        var invoice = Invoice.Issue(Completed(), 85m, IssuedOn);
        invoice.Pay(PaymentMethod.Insurance, Nine);

        Assert.False(invoice.IsOverdue(invoice.DueOn.AddYears(1)));
    }
}
