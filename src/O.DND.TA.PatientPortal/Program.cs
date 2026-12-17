using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.ServiceDefaults;

namespace O.DND.TA.PatientPortal;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add service defaults from shared
        builder.Services.AddPatientManagementServiceDefaults();

        // Add MVC services
        builder.Services.AddControllersWithViews();
        builder.Services.AddSession(options =>
        {
            options.IdleTimeout = TimeSpan.FromMinutes(30);
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
        });

        // Add HTTP context accessor
        builder.Services.AddHttpContextAccessor();

        // Configure PatientApiClient
        builder.Services.AddHttpClient<PatientApiClient>((serviceProvider, client) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var apiUrl = configuration["ApiUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(apiUrl);
        });

        builder.Services.AddHttpClient<PatientVitalsApiClient>((serviceProvider, client) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var apiUrl = configuration["ApiUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(apiUrl);
        });

        builder.Services.AddHttpClient<LabReportsApiClient>((serviceProvider, client) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var apiUrl = configuration["ApiUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(apiUrl);
        });

        // Add OTP service
        builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.Services.OtpService>();

        var app = builder.Build();

        var hasHttpsUrl = false;
        var urls = builder.Configuration["ASPNETCORE_URLS"];
        if (!string.IsNullOrWhiteSpace(urls))
        {
            hasHttpsUrl = urls.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Any(u => u.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase));
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            if (hasHttpsUrl)
            {
                app.UseHsts();
            }
        }

        if (hasHttpsUrl)
        {
            app.UseHttpsRedirection();
        }

        app.UseStaticFiles();
        app.UseRouting();
        app.UseSession();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Login}/{action=Index}/{id?}");

        app.Run();
    }
}
