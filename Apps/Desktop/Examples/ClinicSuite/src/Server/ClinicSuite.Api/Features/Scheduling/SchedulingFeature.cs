namespace ClinicSuite.Api.Features.Scheduling;

public static class SchedulingFeature
{
    public static IServiceCollection AddSchedulingFeature(this IServiceCollection services)
    {
        services.AddScoped<IAppointmentsRepository, AppointmentsRepository>();
        services.AddScoped<IAppointmentsService, AppointmentsService>();
        return services;
    }
}
