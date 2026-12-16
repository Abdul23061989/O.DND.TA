using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.ServiceDefaults;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddPatientManagementServiceDefaults();
        builder.Services.AddControllers();
        builder.Services.AddSwaggerGen();

        // Try to load optional Database project and register EF-backed repositories when available.
        var dbLoaded = false;
        try
        {
            var dbConfigAssembly = System.Reflection.Assembly.Load("O.DND.TA.Database");
            if (dbConfigAssembly != null)
            {
                var addDb = dbConfigAssembly.GetType("O.DND.TA.Database.ServiceCollectionExtensions");
                var method = addDb?.GetMethod("AddDatabaseServices", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                method?.Invoke(null, new object[] { builder.Services, builder.Configuration });

                // If EF repository implementations exist, register them against the shared interfaces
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
            // ignore if database project not present or load fails
        }

        // If database not available, fall back to in-memory/file-based shared repositories
        if (!dbLoaded)
        {
            builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IPatientRepository, O.DND.TA.PatientManagement.Shared.PatientRepository>();
            builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IDoctorRepository, O.DND.TA.PatientManagement.Shared.DoctorRepository>();
            builder.Services.AddSingleton<O.DND.TA.PatientManagement.Shared.IAppointmentRepository, O.DND.TA.PatientManagement.Shared.AppointmentRepository>();
        }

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

