namespace ClinicSuite.Contracts.Billing;

/// <summary>How an invoice was paid.</summary>
public enum PaymentMethod
{
    /// <summary>A payment card.</summary>
    Card,

    /// <summary>Cash at the desk.</summary>
    Cash,

    /// <summary>The patient's insurer.</summary>
    Insurance,
}
