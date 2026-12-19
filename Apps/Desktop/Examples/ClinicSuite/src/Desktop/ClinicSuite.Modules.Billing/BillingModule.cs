using ClinicSuite.Modules.Billing.Invoices;
using ClinicSuite.Modules.Billing.Payments;
using ClinicSuite.Shared.UI;
using ClinicSuite.Shared.UI.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSuite.Modules.Billing;

public sealed class BillingModule : IClinicModule
{
    public string Title => "Billing";

    public string StartRoute => Routes.Invoices;

    // Built when asked: a pack:// address only parses once WPF has started, and tests create modules without WPF.
    public Uri Views => new("pack://application:,,,/ClinicSuite.Modules.Billing;component/BillingViews.xaml", UriKind.Absolute);

    public void Register(IServiceCollection services)
    {
        services.AddTransient<InvoicesViewModel>();
        services.AddTransient<PaymentViewModel>();
        services.AddSingleton(new PageRoute(Routes.Invoices, typeof(InvoicesViewModel)));
        services.AddSingleton(new PageRoute(Routes.Payment, typeof(PaymentViewModel)));
    }
}
