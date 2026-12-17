using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.ServiceDefaults;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.PatientManagement.Api.Services;
using O.DND.TA.Database;
using O.DND.TA.Database.Repositories;
using System.Reflection;

namespace O.DND.TA.PatientManagement.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddPatientManagementServiceDefaults();
        builder.Services.AddControllers();
        builder.Services.AddSwaggerGen(options =>
        {
            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
        });
        builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.Services.OtpService>();
        builder.Services.AddSingleton<DoctorSessionService>();
        builder.Services.AddSingleton<ClinicalStaffSessionService>();
        builder.Services.AddDatabaseServices(builder.Configuration);
        builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.ILabReportRepository,
            O.DND.TA.PatientManagement.Shared.JsonLabReportRepository>();
        builder.Services.AddScoped<ILabReportService, LabReportService>();
        var databaseConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("Database__ConnectionString");
        if (string.IsNullOrWhiteSpace(databaseConnectionString))
        {
            builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IClinicalStaffRepository,
                O.DND.TA.PatientManagement.Shared.JsonClinicalStaffRepository>();
        }
        else
        {
            builder.Services.AddScoped<O.DND.TA.PatientManagement.Shared.IClinicalStaffRepository,
                EFClinicalStaffRepository>();
        }
        builder.Services.AddScoped<O.DND.TA.PatientManagement.Shared.IPatientVitalRepository, EFPatientVitalRepository>();
        builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IPatientRepository, O.DND.TA.PatientManagement.Shared.PatientRepository>();
        builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IDoctorRepository, O.DND.TA.PatientManagement.Shared.DoctorRepository>();
        builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IAppointmentRepository, O.DND.TA.PatientManagement.Shared.AppointmentRepository>();

        var app = builder.Build();

        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "PatientManagement API V1");
            options.RoutePrefix = string.Empty;
        });

        app.UseHttpsRedirection();
        app.UseAuthorization();
        app.MapControllers();

        app.Run();
    }
}

