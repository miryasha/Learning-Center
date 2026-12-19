using ClinicSuite.Api.Common;
using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSuite.Api.Features.Billing;

[ApiController]
[Route("api/invoices")]
[Authorize(Policy = Policies.ClinicStaff)]
public sealed class InvoicesController(IBillingService billing) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<InvoiceDto>> List([FromQuery] bool unpaidOnly, CancellationToken ct) => billing.ListAsync(unpaidOnly, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InvoiceDto>> Get(int id, CancellationToken ct)
    {
        var invoice = await billing.FindAsync(id, ct);
        return invoice is null ? NotFound() : invoice;
    }

    /// <summary>Completed appointments that have no invoice yet.</summary>
    [HttpGet("billable-appointments")]
    public Task<IReadOnlyList<AppointmentDto>> Billable(CancellationToken ct) => billing.BillableAppointmentsAsync(ct);

    [HttpPost]
    public async Task<ActionResult<InvoiceDto>> Create(CreateInvoiceRequest request, CancellationToken ct)
    {
        var invoice = await billing.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = invoice.Id }, invoice);
    }

    [HttpPost("{id:int}/payments")]
    public async Task<ActionResult<InvoiceDto>> Pay(int id, RecordPaymentRequest request, CancellationToken ct)
    {
        var invoice = await billing.PayAsync(id, request, ct);
        return invoice is null ? NotFound() : invoice;
    }
}
