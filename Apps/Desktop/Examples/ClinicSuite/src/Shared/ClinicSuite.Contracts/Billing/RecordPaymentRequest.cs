namespace ClinicSuite.Contracts.Billing;

/// <summary>Record that an invoice was paid: POST api/invoices/{id}/payments.</summary>
/// <param name="Method">How it was paid.</param>
public sealed record RecordPaymentRequest(PaymentMethod Method);
