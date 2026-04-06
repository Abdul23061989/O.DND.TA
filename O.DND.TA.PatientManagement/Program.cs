using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using O.DND.TA.PatientManagement.ServiceDefaults;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.PatientManagement;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configure logging to show all information level logs and above
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.SetMinimumLevel(LogLevel.Information);

        // ASP.NET MVC with Aspire integration
        builder.Services.AddPatientManagementServiceDefaults();
        builder.Services.AddControllersWithViews();
        builder.Services.AddSession();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddDirectoryBrowser();
        builder.Services.AddHttpClient<PatientApiClient>((serviceProvider, client) =>
        {
            var httpContextAccessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();
            var context = httpContextAccessor.HttpContext;
            if (context != null)
            {
                client.BaseAddress = new Uri($"{context.Request.Scheme}://{context.Request.Host}");
            }
            else
            {
                client.BaseAddress = new Uri("http://localhost:5000");
            }
        });
        builder.Services.AddHttpClient<DoctorApiClient>((serviceProvider, client) =>
        {
            var httpContextAccessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();
            var context = httpContextAccessor.HttpContext;
            if (context != null)
            {
                client.BaseAddress = new Uri($"{context.Request.Scheme}://{context.Request.Host}");
            }
            else
            {
                client.BaseAddress = new Uri("http://localhost:5000");
            }
        });
        builder.Services.AddSingleton<PatientRepository>();
        builder.Services.AddSingleton<AppointmentRepository>();
        builder.Services.AddSingleton<DoctorRepository>();

        var app = builder.Build();

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.UseSession();

        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.MapControllers();

        app.Run();
    }
}


