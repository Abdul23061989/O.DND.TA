using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using O.DND.TA.Database.Models;
using O.DND.TA.PatientManagement.ServiceDefaults;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.Database;

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((ctx, cb) =>
    {
        cb.AddEnvironmentVariables();
        cb.AddCommandLine(args);
    })
    .ConfigureServices((ctx, services) =>
    {
        services.AddDatabaseServices(ctx.Configuration);
        services.AddPatientManagementServiceDefaults();
    })
    .ConfigureLogging((ctx, lb) => lb.AddConsole());

using var host = builder.Build();

using var scope = host.Services.CreateScope();
var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DataMigrator");
var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

logger.LogInformation("Database provider: {provider}", context.Database.ProviderName ?? "(unknown)");

try
{
    if (context.Database.IsRelational())
    {
        logger.LogInformation("Applying database migrations...");
        await context.Database.MigrateAsync();
    }
    else
    {
        logger.LogInformation("Ensuring the development database is available...");
        await context.Database.EnsureCreatedAsync();
    }

    var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "O.DND.TA");
    Directory.CreateDirectory(dataFolder);

    var patientsFile = Path.Combine(dataFolder, "patients.json");
    var doctorsFile = Path.Combine(dataFolder, "doctors.json");
    var appointmentsFile = Path.Combine(dataFolder, "appointments.json");

    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

    int importedPatients = 0, importedDoctors = 0, importedAppointments = 0;

    if (File.Exists(patientsFile))
    {
        logger.LogInformation("Found patients.json — importing...");
        var json = await File.ReadAllTextAsync(patientsFile);
        var list = JsonSerializer.Deserialize<List<Patient>>(json, opts) ?? new List<Patient>();
        foreach (var p in list)
        {
            if (!context.Patients.Any(x => x.Id == p.Id))
            {
                context.Patients.Add(p);
                importedPatients++;
            }
        }
    }
    else
    {
        logger.LogInformation("No patients.json found at {path}", patientsFile);
    }

    if (File.Exists(doctorsFile))
    {
        logger.LogInformation("Found doctors.json — importing...");
        var json = await File.ReadAllTextAsync(doctorsFile);
        var list = JsonSerializer.Deserialize<List<Doctor>>(json, opts) ?? new List<Doctor>();
        foreach (var d in list)
        {
            if (!context.Doctors.Any(x => x.Id == d.Id))
            {
                context.Doctors.Add(d);
                importedDoctors++;
            }
        }
    }
    else
    {
        logger.LogInformation("No doctors.json found at {path}", doctorsFile);
    }

    // Persist patients/doctors early so we can reliably detect existing patients
    if (importedPatients + importedDoctors > 0)
    {
        logger.LogInformation("Saving imported patients/doctors before appointments import...");
        await context.SaveChangesAsync();
    }

    if (File.Exists(appointmentsFile))
    {
        logger.LogInformation("Found appointments.json — importing...");
        var json = await File.ReadAllTextAsync(appointmentsFile);
        var list = JsonSerializer.Deserialize<List<Appointment>>(json, opts) ?? new List<Appointment>();
        foreach (var a in list)
        {
            if (!context.Appointments.Any(x => x.Id == a.Id))
            {
                // If patient referenced doesn't exist, create a minimal placeholder patient using appointment fields
                if (!string.IsNullOrWhiteSpace(a.PatientId) && !context.Patients.Any(p => p.Id == a.PatientId))
                {
                    logger.LogWarning("Appointment {id} references missing patient {pid}; creating placeholder.", a.Id, a.PatientId);
                    var placeholder = new Patient
                    {
                        Id = a.PatientId,
                        FirstName = string.IsNullOrWhiteSpace(a.PatientFirstName) ? "Migrated" : a.PatientFirstName,
                        LastName = string.IsNullOrWhiteSpace(a.PatientLastName) ? "Patient" : a.PatientLastName,
                        DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-30)),
                        Gender = string.Empty
                    };
                    // Avoid duplicate additions if concurrently referenced
                    if (!context.Patients.Any(p => p.Id == placeholder.Id))
                    {
                        context.Patients.Add(placeholder);
                        importedPatients++;
                    }
                }
                context.Appointments.Add(a);
                importedAppointments++;
            }
        }
    }
    else
    {
        logger.LogInformation("No appointments.json found at {path}", appointmentsFile);
    }

    if (importedPatients + importedDoctors + importedAppointments > 0)
    {
        await context.SaveChangesAsync();
    }

    logger.LogInformation("Import complete — Patients: {p}, Doctors: {d}, Appointments: {a}", importedPatients, importedDoctors, importedAppointments);
}
catch (Exception ex)
{
    logger.LogError(ex, "Migration failed");
    return 1;
}

return 0;