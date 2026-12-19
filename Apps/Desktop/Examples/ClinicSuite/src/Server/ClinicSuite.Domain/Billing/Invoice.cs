using ClinicSuite.Domain.Scheduling;

namespace ClinicSuite.Domain.Billing;

/// <summary>What a patient owes for one completed appointment.</summary>
public sealed class Invoice
{
    public const int PaymentTermDays = 30;
    public const decimal LargestAmount = 100_000m;

    private Invoice() { } // for EF Core

    public int Id { get; private set; }

    /// <summary>Given by the database from a sequence (1001, 1002, ...). Shown as INV-1001.</summary>
    public int Number { get; private set; }

    public int AppointmentId { get; private set; }
    public int PatientId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly IssuedOn { get; private set; }
    public DateOnly DueOn { get; private set; }
    public DateTime? PaidAtUtc { get; private set; }
    public PaymentMethod? PaidWith { get; private set; }

    public bool IsPaid => PaidAtUtc is not null;

    public string DisplayNumber => FormatNumber(Number);

    public static Invoice Issue(Appointment appointment, decimal amount, DateOnly issuedOn)
    {
        ArgumentNullException.ThrowIfNull(appointment);
        if (appointment.Status != AppointmentStatus.Completed)
        {
            throw new BusinessRuleException("Only a completed appointment can be invoiced.");
        }
        if (amount <= 0 || amount > LargestAmount)
        {
            throw new BusinessRuleException($"Enter an amount greater than 0 and at most {LargestAmount:N0}.");
        }
        if (decimal.Round(amount, 2) != amount)
        {
            throw new BusinessRuleException("Enter the amount with at most two decimals.");
        }
        return new Invoice
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            Amount = amount,
            IssuedOn = issuedOn,
            DueOn = issuedOn.AddDays(PaymentTermDays),
        };
    }

    /// <summary>An invoice cannot be paid twice.</summary>
    public void Pay(PaymentMethod method, DateTime atUtc)
    {
        if (IsPaid)
        {
            throw new BusinessRuleException($"Invoice {DisplayNumber} is already paid.");
        }
        PaidWith = method;
        PaidAtUtc = atUtc;
    }

    /// <summary>Unpaid after its due date. "Today" comes from the caller (a TimeProvider), so tests can choose it.</summary>
    public bool IsOverdue(DateOnly today) => IsOverdueOn(DueOn, IsPaid, today);

    /// <summary>The overdue rule, for code that has the values but not the entity (a report query).</summary>
    public static bool IsOverdueOn(DateOnly dueOn, bool isPaid, DateOnly today) => !isPaid && today > dueOn;

    /// <summary>How people see an invoice number: INV-1001.</summary>
    public static string FormatNumber(int number) => $"INV-{number}";
}
