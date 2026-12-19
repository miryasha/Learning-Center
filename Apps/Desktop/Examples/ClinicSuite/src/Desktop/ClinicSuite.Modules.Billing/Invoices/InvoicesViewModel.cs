using System.Collections.ObjectModel;
using System.Globalization;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Billing;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Shared.UI.Messages;
using ClinicSuite.Shared.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ClinicSuite.Modules.Billing.Invoices;

/// <summary>Invoices, and the completed appointments still waiting for one.</summary>
public partial class InvoicesViewModel(IBillingApi billing, INavigationService navigation) : ObservableObject, INavigationAware
{
    [ObservableProperty]
    private bool _unpaidOnly;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RecordPaymentCommand))]
    private InvoiceDto? _selectedInvoice;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateInvoiceCommand))]
    private AppointmentDto? _selectedAppointment;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateInvoiceCommand))]
    private string _amountText = "";

    [ObservableProperty]
    private string? _message;

    [ObservableProperty]
    private string? _error;

    public ObservableCollection<InvoiceDto> Invoices { get; } = [];
    public ObservableCollection<AppointmentDto> Billable { get; } = [];

    public Task OnNavigatedToAsync(object? parameter) => LoadCommand.ExecuteAsync(null);

    partial void OnUnpaidOnlyChanged(bool value) => LoadCommand.Execute(null);

    [RelayCommand]
    private async Task LoadAsync(CancellationToken ct)
    {
        Error = null;
        try
        {
            Fill(Invoices, await billing.ListAsync(UnpaidOnly, ct));
            Fill(Billable, await billing.BillableAppointmentsAsync(ct));
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    private bool CanCreateInvoice() => SelectedAppointment is not null && !string.IsNullOrWhiteSpace(AmountText);

    [RelayCommand(CanExecute = nameof(CanCreateInvoice))]
    private async Task CreateInvoiceAsync(CancellationToken ct)
    {
        Error = null;
        Message = null;
        if (!decimal.TryParse(AmountText.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out var amount))
        {
            Error = $"Type the amount as a number, for example {85.00m.ToString("N2", CultureInfo.CurrentCulture)}.";
            return;
        }
        try
        {
            var invoice = await billing.CreateAsync(new CreateInvoiceRequest(SelectedAppointment!.Id, amount), ct);
            Message = $"Created {invoice.Number} for {invoice.PatientName}: {invoice.Amount.ToString("C", CultureInfo.CurrentCulture)}.";
            WeakReferenceMessenger.Default.Send(new StatusMessage(Message));
            AmountText = "";
            await LoadAsync(ct);
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    private bool CanRecordPayment() => SelectedInvoice is { IsPaid: false };

    [RelayCommand(CanExecute = nameof(CanRecordPayment))]
    private Task RecordPaymentAsync() => navigation.NavigateAsync(Routes.Payment, SelectedInvoice!.Id);

    private static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
