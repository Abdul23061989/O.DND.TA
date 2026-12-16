using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using O.DND.TA.PatientManagement.ServiceDefaults;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Filters;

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
        builder.Services.AddControllersWithViews(options =>
        {
            options.Filters.Add<SetProfileImageUrlFilter>();
        });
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
        // Try optional Database integration (prefer EF-backed repositories if available)
        var dbLoaded = false;
        try
        {
            var dbConfigAssembly = System.Reflection.Assembly.Load("O.DND.TA.Database");
            if (dbConfigAssembly != null)
            {
                var addDb = dbConfigAssembly.GetType("O.DND.TA.Database.ServiceCollectionExtensions");
                var method = addDb?.GetMethod("AddDatabaseServices", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                method?.Invoke(null, new object[] { builder.Services, builder.Configuration });

                var efAppointmentType = dbConfigAssembly.GetType("O.DND.TA.Database.Repositories.EFAppointmentRepository");
                var efPatientType = dbConfigAssembly.GetType("O.DND.TA.Database.Repositories.EFPatientRepository");
                var efDoctorType = dbConfigAssembly.GetType("O.DND.TA.Database.Repositories.EFDoctorRepository");

                if (efAppointmentType != null && efPatientType != null && efDoctorType != null)
                {
                    builder.Services.AddScoped(typeof(O.DND.TA.PatientManagement.Shared.IAppointmentRepository), efAppointmentType);
                    builder.Services.AddScoped(typeof(O.DND.TA.PatientManagement.Shared.IPatientRepository), efPatientType);
                    builder.Services.AddScoped(typeof(O.DND.TA.PatientManagement.Shared.IDoctorRepository), efDoctorType);
                    dbLoaded = true;
                }
            }
        }
        catch
        {
            // ignore
        }

        if (!dbLoaded)
        {
            builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IPatientRepository, O.DND.TA.PatientManagement.Shared.PatientRepository>();
            builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IAppointmentRepository, O.DND.TA.PatientManagement.Shared.AppointmentRepository>();
            builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IDoctorRepository, O.DND.TA.PatientManagement.Shared.DoctorRepository>();
        }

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


