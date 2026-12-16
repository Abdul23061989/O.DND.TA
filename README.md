# O.DND.TA

OralCare360 is a .NET solution for patient management, with an admin portal, patient portal, REST API, and an Aspire AppHost for local orchestration.

## Projects

- `O.DND.TA.PatientManagement` - admin web portal.
- `O.DND.TA.PatientPortal` - patient-facing web portal.
- `O.DND.TA.PatientManagement.Api` - REST API and Swagger UI.
- `O.DND.TA.PatientManagement.AppHost` - Aspire orchestration for the portals, API, and Redis.
- `O.DND.TA.PatientManagement.Shared` - shared models and application services.
- `O.DND.TA.PatientManagement.ServiceDefaults` - shared service configuration.
- `O.DND.TA.Database` and `O.DND.TA.DataMigrator` - SQL Server data access and migration utility.

Automated test projects are not included in this solution.

## Prerequisites

- The .NET SDK version specified in `global.json`.
- Docker Desktop or another Docker-compatible runtime for the Aspire Redis resource.
- SQL Server LocalDB for the AppHost's default database connection, or provide a `Database__ConnectionString` environment variable for another SQL Server.

## Build and run

From the repository root:

```powershell
dotnet tool restore
dotnet restore O.DND.TA.sln
dotnet build O.DND.TA.sln
dotnet run --project O.DND.TA.PatientManagement.AppHost/apphost.csproj
```

The Aspire Dashboard URL is printed when the AppHost starts. Use its resource links to open `admin-api`, `admin-ui`, and `patient-portal`.

The `run.bat` script performs a clean, restore, build, and AppHost launch on Windows.
