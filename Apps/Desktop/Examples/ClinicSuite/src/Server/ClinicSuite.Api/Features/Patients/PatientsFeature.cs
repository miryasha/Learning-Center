namespace ClinicSuite.Api.Features.Patients;

public static class PatientsFeature
{
    public static IServiceCollection AddPatientsFeature(this IServiceCollection services)
    {
        services.AddScoped<IPatientsRepository, PatientsRepository>();
        services.AddScoped<IPatientsService, PatientsService>();
        return services;
    }
}
