namespace ClinicSuite.Api.Features.Billing;

public static class BillingFeature
{
    public static IServiceCollection AddBillingFeature(this IServiceCollection services)
    {
        services.AddScoped<IBillingRepository, BillingRepository>();
        services.AddScoped<IBillingService, BillingService>();
        return services;
    }
}
