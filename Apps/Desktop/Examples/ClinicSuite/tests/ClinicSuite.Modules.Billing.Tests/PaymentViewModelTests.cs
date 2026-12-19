using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Billing;
using ClinicSuite.Modules.Billing.Payments;
using ClinicSuite.Shared.UI.Navigation;
using NSubstitute;

namespace ClinicSuite.Modules.Billing.Tests;

public sealed class PaymentViewModelTests
{
    private readonly IBillingApi _billing = Substitute.For<IBillingApi>();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private PaymentViewModel NewViewModel() => new(_billing, _navigation);

    [Fact]
    public async Task Opening_shows_which_invoice_is_being_paid()
    {
        _billing.GetAsync(5, Arg.Any<CancellationToken>()).Returns(TestInvoices.Unpaid());
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(5);

        Assert.Equal("Payment for INV-1001", vm.Title);
        Assert.Equal(PaymentMethod.Card, vm.Method);
        Assert.True(vm.PayCommand.CanExecute(null));
    }

    [Fact]
    public async Task Paying_sends_the_chosen_method_and_confirms_it()
    {
        _billing.GetAsync(5, Arg.Any<CancellationToken>()).Returns(TestInvoices.Unpaid());
        _billing.PayAsync(5, Arg.Any<RecordPaymentRequest>(), Arg.Any<CancellationToken>())
                .Returns(TestInvoices.Paid(5, "INV-1001", PaymentMethod.Cash));
        var vm = NewViewModel();
        await vm.OnNavigatedToAsync(5);

        vm.Method = PaymentMethod.Cash;
        await vm.PayCommand.ExecuteAsync(null);

        await _billing.Received(1).PayAsync(5, new RecordPaymentRequest(PaymentMethod.Cash), Arg.Any<CancellationToken>());
        Assert.Equal("INV-1001 is paid (cash).", vm.Message);
        Assert.False(vm.PayCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_invoice_that_is_already_paid_cannot_be_paid_again()
    {
        _billing.GetAsync(6, Arg.Any<CancellationToken>()).Returns(TestInvoices.Paid());
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(6);

        Assert.False(vm.PayCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_invoice_that_no_longer_exists_says_so()
    {
        _billing.GetAsync(42, Arg.Any<CancellationToken>()).Returns((InvoiceDto?)null);
        var vm = NewViewModel();

        await vm.OnNavigatedToAsync(42);

        Assert.Equal("This invoice no longer exists.", vm.Error);
        Assert.False(vm.PayCommand.CanExecute(null));
    }

    [Fact]
    public async Task Back_returns_to_the_invoices()
    {
        var vm = NewViewModel();

        await vm.BackCommand.ExecuteAsync(null);

        await _navigation.Received(1).NavigateAsync(Routes.Invoices, null);
    }
}
