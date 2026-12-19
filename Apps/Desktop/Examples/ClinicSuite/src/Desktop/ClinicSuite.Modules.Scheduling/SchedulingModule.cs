using ClinicSuite.Modules.Scheduling.Booking;
using ClinicSuite.Modules.Scheduling.Calendar;
using ClinicSuite.Shared.UI;
using ClinicSuite.Shared.UI.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSuite.Modules.Scheduling;

public sealed class SchedulingModule : IClinicModule
{
    public string Title => "Scheduling";

    public string StartRoute => Routes.Calendar;

    // Built when asked: a pack:// address only parses once WPF has started, and tests create modules without WPF.
    public Uri Views => new("pack://application:,,,/ClinicSuite.Modules.Scheduling;component/SchedulingViews.xaml", UriKind.Absolute);

    public void Register(IServiceCollection services)
    {
        services.AddTransient<CalendarViewModel>();
        services.AddTransient<BookingViewModel>();
        services.AddSingleton(new PageRoute(Routes.Calendar, typeof(CalendarViewModel)));
        services.AddSingleton(new PageRoute(Routes.Booking, typeof(BookingViewModel)));
    }
}
