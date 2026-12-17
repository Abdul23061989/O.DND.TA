using O.DND.TA.PatientManagement.ServiceDefaults;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.DoctorPortal;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddPatientManagementServiceDefaults();
        builder.Services.AddControllersWithViews();
        builder.Services.AddSession(options =>
        {
            options.IdleTimeout = TimeSpan.FromMinutes(30);
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddHttpClient<DoctorApiClient>((serviceProvider, client) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            client.BaseAddress = new Uri(configuration["ApiUrl"] ?? "http://localhost:5000");
        });
        builder.Services.AddHttpClient<PatientApiClient>((serviceProvider, client) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            client.BaseAddress = new Uri(configuration["ApiUrl"] ?? "http://localhost:5000");
        });

        var app = builder.Build();
        var urls = builder.Configuration["ASPNETCORE_URLS"];
        var hasHttpsUrl = !string.IsNullOrWhiteSpace(urls) &&
            urls.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Any(url => url.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase));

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
