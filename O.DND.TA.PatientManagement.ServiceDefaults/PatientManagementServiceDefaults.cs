using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace O.DND.TA.PatientManagement.ServiceDefaults;

public static class PatientManagementServiceDefaults
{
    public static IServiceCollection AddPatientManagementServiceDefaults(this IServiceCollection services)
    {
        services.AddLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddConsole();
            logging.SetMinimumLevel(LogLevel.Information);
        });

        return services;
    }

    public static IApplicationBuilder UsePatientManagementServiceDefaults(this IApplicationBuilder app)
    {
        app.UseRouting();
        // Future: Add observability, health checks, telemetry and request logging here.
        return app;
    }
}
