using System.Net;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Modules.Billing.Invoices;
using ClinicSuite.Shared.UI.Navigation;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace ClinicSuite.Modules.Billing.Tests;

public sealed class InvoicesViewModelTests
{
    private readonly IBillingApi _billing = Substitute.For<IBillingApi>();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    public InvoicesViewModelTests()
    {
        // Unless a test says otherwise: one unpaid invoice, one completed appointment still to bill.
        _billing.ListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(new[] { TestInvoices.Unpaid() });
        _billing.BillableAppointmentsAsync(Arg.Any<CancellationToken>()).Returns(new[] { TestInvoices.CompletedAppointment() });
    }

    private InvoicesViewModel NewViewModel() => new(_billing, _navigation);

    [Fact]
    public async Task Opening_lists_the_invoices_and_the_appointments_still_to_bill()
    {
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(null);

        Assert.Equal("INV-1001", Assert.Single(vm.Invoices).Number);
        Assert.Equal(11, Assert.Single(vm.Billable).Id);
        await _billing.Received(1).ListAsync(false, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Ticking_unpaid_only_asks_the_server_for_unpaid_invoices()
    {
        var vm = NewViewModel();

        vm.UnpaidOnly = true;

        await _billing.Received(1).ListAsync(true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_invoice_needs_an_appointment_and_an_amount()
    {
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);
        Assert.False(vm.CreateInvoiceCommand.CanExecute(null));

        vm.SelectedAppointment = vm.Billable[0];
        Assert.False(vm.CreateInvoiceCommand.CanExecute(null));

        vm.AmountText = "85";
        Assert.True(vm.CreateInvoiceCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_amount_that_is_not_a_number_is_explained_and_nothing_is_sent()
    {
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);
        vm.SelectedAppointment = vm.Billable[0];

        vm.AmountText = "eighty";
        await vm.CreateInvoiceCommand.ExecuteAsync(null);

        Assert.StartsWith("Type the amount as a number", vm.Error, StringComparison.Ordinal);
        await _billing.DidNotReceive().CreateAsync(Arg.Any<CreateInvoiceRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Creating_an_invoice_sends_the_amount_and_says_which_number_it_got()
    {
        _billing.CreateAsync(Arg.Any<CreateInvoiceRequest>(), Arg.Any<CancellationToken>()).Returns(TestInvoices.Unpaid(9, "INV-1003"));
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);
        vm.SelectedAppointment = vm.Billable[0];

        vm.AmountText = "85";
        await vm.CreateInvoiceCommand.ExecuteAsync(null);

        await _billing.Received(1).CreateAsync(new CreateInvoiceRequest(11, 85m), Arg.Any<CancellationToken>());
        Assert.StartsWith("Created INV-1003 for Ana Lopez: ", vm.Message, StringComparison.Ordinal);
        Assert.Equal("", vm.AmountText);
        Assert.Null(vm.Error);
    }

    [Fact]
    public async Task A_refusal_from_the_server_is_shown_as_it_was_written()
    {
        _billing.CreateAsync(Arg.Any<CreateInvoiceRequest>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new ApiException("This appointment already has an invoice.", HttpStatusCode.Conflict));
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);
        vm.SelectedAppointment = vm.Billable[0];

        vm.AmountText = "85";
        await vm.CreateInvoiceCommand.ExecuteAsync(null);

        Assert.Equal("This appointment already has an invoice.", vm.Error);
        Assert.Null(vm.Message);
    }

    [Fact]
    public async Task Only_an_unpaid_invoice_can_take_a_payment()
    {
        _billing.ListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(new[] { TestInvoices.Paid(), TestInvoices.Unpaid() });
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(null);

        vm.SelectedInvoice = vm.Invoices.Single(i => i.IsPaid);
        Assert.False(vm.RecordPaymentCommand.CanExecute(null));

        vm.SelectedInvoice = vm.Invoices.Single(i => !i.IsPaid);
        await vm.RecordPaymentCommand.ExecuteAsync(null);

        await _navigation.Received(1).NavigateAsync(Routes.Payment, 5);
    }

    [Fact]
    public async Task A_server_problem_is_shown_on_the_page()
    {
        _billing.BillableAppointmentsAsync(Arg.Any<CancellationToken>())
                .ThrowsAsync(new ApiException("Cannot reach the ClinicSuite server."));
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(null);

        Assert.Equal("Cannot reach the ClinicSuite server.", vm.Error);
        Assert.Equal(Array.Empty<AppointmentDto>(), vm.Billable);
    }
}
