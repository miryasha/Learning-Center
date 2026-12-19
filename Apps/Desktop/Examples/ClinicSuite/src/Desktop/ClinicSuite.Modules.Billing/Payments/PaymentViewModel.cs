using System.Globalization;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Billing;
using ClinicSuite.Shared.UI.Messages;
using ClinicSuite.Shared.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ClinicSuite.Modules.Billing.Payments;

/// <summary>Records how one invoice was paid. The server refuses to record a second payment.</summary>
public partial class PaymentViewModel(IBillingApi billing, INavigationService navigation) : ObservableObject, INavigationAware
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Details))]
    [NotifyCanExecuteChangedFor(nameof(PayCommand))]
    private InvoiceDto? _invoice;

    [ObservableProperty]
    private PaymentMethod _method = PaymentMethod.Card;

    [ObservableProperty]
    private string? _message;

    [ObservableProperty]
    private string? _error;

    public IReadOnlyList<PaymentMethod> Methods { get; } = Enum.GetValues<PaymentMethod>();

    public string Title => Invoice is null ? "Payment" : $"Payment for {Invoice.Number}";

    public string Details => Invoice is null
        ? ""
        : string.Create(CultureInfo.CurrentCulture,
            $"{Invoice.PatientName} · {Invoice.Amount:C} · due {Invoice.DueOn:d}{(Invoice.IsPaid ? $" · paid by {Invoice.PaidWith}" : "")}");

    public async Task OnNavigatedToAsync(object? parameter)
    {
        if (parameter is not int invoiceId)
        {
            return;
        }
        try
        {
            Invoice = await billing.GetAsync(invoiceId);
            Error = Invoice is null ? "This invoice no longer exists." : null;
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    private bool CanPay() => Invoice is { IsPaid: false };

    [RelayCommand(CanExecute = nameof(CanPay))]
    private async Task PayAsync(CancellationToken ct)
    {
        Error = null;
        try
        {
            Invoice = await billing.PayAsync(Invoice!.Id, new RecordPaymentRequest(Method), ct);
            Message = $"{Invoice.Number} is paid ({Method.ToString().ToLowerInvariant()}).";
            WeakReferenceMessenger.Default.Send(new StatusMessage(Message));
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private Task BackAsync() => navigation.NavigateAsync(Routes.Invoices);
}
