# O.DND.TA

OralCare360 is a .NET solution for patient management, with an admin portal, patient portal, REST API, and an Aspire AppHost for local orchestration.

## Projects

- `O.DND.TA.PatientManagement` - admin web portal.
- `O.DND.TA.PatientPortal` - patient-facing web portal.
- `O.DND.TA.PatientManagement.Api` - REST API and Swagger UI.
- `O.DND.TA.PatientManagement.AppHost` - Aspire orchestration for the portals and API.
- `O.DND.TA.PatientManagement.Shared` - shared models and application services.
- `O.DND.TA.PatientManagement.ServiceDefaults` - shared service configuration.
- `O.DND.TA.Database` and `O.DND.TA.DataMigrator` - SQL Server data access and migration utility.

Automated test projects are not included in this solution.

## Prerequisites

- The .NET SDK version specified in `global.json`.
- Docker Desktop or another Docker-compatible runtime for Docker Compose.

## Build and run

From the repository root:

```powershell
dotnet restore O.DND.TA.sln
dotnet build O.DND.TA.sln
dotnet run --project O.DND.TA.PatientManagement.AppHost/apphost.csproj
```

The Aspire Dashboard URL is printed when the AppHost starts. Its resource links open `admin-api`, `admin-ui`, and `patient-portal`. The AppHost starts the projects directly and does not require Redis or a SQL Server for the default in-memory setup.

The `run.bat` script performs a clean, restore, build, and AppHost launch on Windows.

## Run in GitHub Codespaces

Create a Codespace for this repository, then run this command in its terminal:

```bash
dotnet run --project O.DND.TA.PatientManagement.AppHost/apphost.csproj
```

The Codespace forwards the Aspire Dashboard on port `18888`, the admin UI on `5110`, the API on `5111`, and the patient portal on `5115`. The dashboard opens automatically; use the temporary browser token shown in the AppHost terminal if prompted. The dashboard resource links use the Codespace-forwarded URLs. Ports are configured as private, so they are not public internet endpoints.

## Container smoke run

The Compose stack runs the API, admin portal, and patient portal as separate containers. It does not start the Aspire AppHost; use the AppHost run command above for Aspire orchestration.

```powershell
docker compose up --build --detach
docker compose down --volumes --remove-orphans
```

The local endpoints are `http://localhost:5001` (API), `http://localhost:5000` (admin portal), and `http://localhost:5005` (patient portal). GitHub Actions builds these images and checks that their HTTP endpoints respond.
