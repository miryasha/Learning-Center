using ClinicSuite.Contracts.Billing;
using ClinicSuite.Domain.Billing;
using ContractMethod = ClinicSuite.Contracts.Billing.PaymentMethod;
using DomainMethod = ClinicSuite.Domain.Billing.PaymentMethod;

namespace ClinicSuite.Api.Features.Billing;

public static class BillingMapping
{
    public static InvoiceDto ToDto(this InvoiceRow row, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(row);
        var dueOn = DateOnly.FromDateTime(row.DueOn);
        var paidAtUtc = row.PaidAtUtc is DateTime paid ? DateTime.SpecifyKind(paid, DateTimeKind.Utc) : (DateTime?)null;
        return new InvoiceDto(
            row.Id,
            Invoice.FormatNumber(row.Number),
            row.AppointmentId,
            row.PatientId,
            row.PatientName,
            row.Amount,
            DateOnly.FromDateTime(row.IssuedOn),
            dueOn,
            paidAtUtc,
            row.PaidWith is null ? null : Enum.Parse<ContractMethod>(row.PaidWith),
            Invoice.IsOverdueOn(dueOn, paidAtUtc is not null, today));
    }

    public static DomainMethod ToDomain(ContractMethod method) => method switch
    {
        ContractMethod.Card => DomainMethod.Card,
        ContractMethod.Cash => DomainMethod.Cash,
        ContractMethod.Insurance => DomainMethod.Insurance,
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null),
    };
}
