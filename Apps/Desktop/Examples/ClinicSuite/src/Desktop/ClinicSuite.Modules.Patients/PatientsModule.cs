using ClinicSuite.Modules.Patients.Chart;
using ClinicSuite.Modules.Patients.Register;
using ClinicSuite.Modules.Patients.Search;
using ClinicSuite.Shared.UI;
using ClinicSuite.Shared.UI.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSuite.Modules.Patients;

/// <summary>The module's entry point. The Shell only knows this class.</summary>
public sealed class PatientsModule : IClinicModule
{
    public string Title => "Patients";

    public string StartRoute => Routes.PatientSearch;

    // Built when asked: a pack:// address only parses once WPF has started, and tests create modules without WPF.
    public Uri Views => new("pack://application:,,,/ClinicSuite.Modules.Patients;component/PatientsViews.xaml", UriKind.Absolute);

    public void Register(IServiceCollection services)
    {
        services.AddTransient<PatientSearchViewModel>();
        services.AddTransient<PatientRegistrationViewModel>();
        services.AddTransient<PatientChartViewModel>();
        services.AddSingleton(new PageRoute(Routes.PatientSearch, typeof(PatientSearchViewModel)));
        services.AddSingleton(new PageRoute(Routes.PatientRegistration, typeof(PatientRegistrationViewModel)));
        services.AddSingleton(new PageRoute(Routes.PatientChart, typeof(PatientChartViewModel)));
    }
}
