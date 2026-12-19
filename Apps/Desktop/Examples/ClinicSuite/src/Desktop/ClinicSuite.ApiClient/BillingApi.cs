using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.ApiClient;

public sealed class BillingApi(HttpClient http) : ApiClientBase(http), IBillingApi
{
    public async Task<IReadOnlyList<InvoiceDto>> ListAsync(bool unpaidOnly, CancellationToken ct = default) =>
        await GetAsync<List<InvoiceDto>>($"api/invoices?unpaidOnly={(unpaidOnly ? "true" : "false")}", ct);

    public Task<InvoiceDto?> GetAsync(int id, CancellationToken ct = default) =>
        GetOrNullAsync<InvoiceDto>($"api/invoices/{id}", ct);

    public async Task<IReadOnlyList<AppointmentDto>> BillableAppointmentsAsync(CancellationToken ct = default) =>
        await GetAsync<List<AppointmentDto>>("api/invoices/billable-appointments", ct);

    public Task<InvoiceDto> CreateAsync(CreateInvoiceRequest request, CancellationToken ct = default) =>
        PostAsync<CreateInvoiceRequest, InvoiceDto>("api/invoices", request, ct);

    public Task<InvoiceDto> PayAsync(int invoiceId, RecordPaymentRequest request, CancellationToken ct = default) =>
        PostAsync<RecordPaymentRequest, InvoiceDto>($"api/invoices/{invoiceId}/payments", request, ct);
}
