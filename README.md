# O.DND.TA

OralCare360 is a .NET solution for patient management, with admin, patient, and doctor portals, a REST API, and an Aspire AppHost for local orchestration.

## Projects

- `O.DND.TA.PatientManagement` - admin web portal.
- `O.DND.TA.PatientPortal` - patient-facing web portal.
- `O.DND.TA.DoctorPortal` - doctor OTP sign-in and appointments portal.
- `O.DND.TA.VitalsPortal` - Nurse and Medical Assistant OTP sign-in and clinic vitals portal.
- `O.DND.TA.PatientManagement.Api` - REST API and Swagger UI.
- `O.DND.TA.PatientManagement.AppHost` - Aspire orchestration for the portals and API.
- `O.DND.TA.PatientManagement.Shared` - shared models and application services.
- `O.DND.TA.PatientManagement.ServiceDefaults` - shared service configuration.
- `O.DND.TA.Database` and `O.DND.TA.DataMigrator` - SQL Server data access and migration utility.

All .NET projects and the solution are in `src/`. Docker Compose is in `deploy/`, and helper scripts are in `scripts/`.

Automated test projects are not included in this solution.

## Prerequisites

- The .NET SDK version specified in `global.json`.
- Docker Desktop or another Docker-compatible runtime for Docker Compose.

## Build and run

From the repository root:

```powershell
dotnet restore src/O.DND.TA.sln
dotnet build src/O.DND.TA.sln
dotnet run --project src/O.DND.TA.PatientManagement.AppHost/apphost.csproj
```

The Aspire Dashboard URL is printed when the AppHost starts. Its resource links open `admin-api`, `admin-ui`, `patient-portal`, `doctor-portal`, and `vitals-portal`. The AppHost starts the projects directly and does not require Redis or SQL Server. With no SQL Server connection configured, patients, doctors, appointments, and clinical staff are stored in JSON files under `%LOCALAPPDATA%\O.DND.TA` on Windows (or the platform's local application data directory); vital measurements use the process-local EF Core in-memory database.

The web apps export structured logs, ASP.NET Core and HTTP client traces, and ASP.NET Core/runtime metrics to the Aspire Dashboard using OTLP. Generate requests to populate traces and request metrics. The one-shot `data-migrator` resource is available in the dashboard as an explicit-start resource; it is not run automatically. Docker Compose does not include an Aspire Dashboard.

The doctor portal is available at `http://localhost:5116` and the Vitals Portal at `http://localhost:5117` when run through Aspire. Administrators create Nurse and Medical Assistant accounts in the admin UI under **Clinical Staff**, where they can edit accounts, deactivate access, or export the staff list. Deactivation preserves the staff record so historical vital attribution remains available. Staff use their generated Staff ID and registered mobile number to sign in. OTPs are displayed only in Development because no SMS provider is configured; production OTP delivery is not enabled.

Clinic vitals are append-only entries in `patient_vitals`; BMI is calculated from height and weight. Incorrect readings are corrected by voiding the original entry and appending a linked correction. The Doctor Portal shows a patient's vitals in the patient-details window with the recording staff member's name, and patients can view their own read-only vital history and weight/blood-pressure trends in the Patient Portal. Patient self-logging is not enabled. The AppHost generates internal admin-to-API and Patient Portal vitals keys on startup; for Docker Compose, set `CLINICAL_STAFF_ADMIN_KEY` and `PATIENT_PORTAL_VITALS_KEY` to strong secrets (the Compose defaults are for local development only).

When using SQL Server, configure `Database__ConnectionString` and run `scripts\run_migrator.bat` before starting the portals to apply the appointment, doctor, clinical staff, and `patient_vitals` migrations. Existing doctor records need a country code and mobile number before those doctors can sign in.

The `run.bat` script stops only this checkout's known Aspire/AppHost processes, then performs a clean, restore, build, and AppHost launch on Windows. This releases locked build outputs without killing unrelated processes with similar names.

## Run in GitHub Codespaces

Create a Codespace for this repository, then run this command in its terminal:

```bash
dotnet run --project src/O.DND.TA.PatientManagement.AppHost/apphost.csproj
```

The Codespace forwards the Aspire Dashboard on port `18888`, the admin UI on `5110`, the API on `5111`, the patient portal on `5115`, the doctor portal on `5116`, and the Vitals Portal on `5117`. The dashboard opens automatically; use the temporary browser token shown in the AppHost terminal if prompted. The dashboard resource links use the Codespace-forwarded URLs. Ports are configured as private, so they are not public internet endpoints.

## Container smoke run

The Compose stack runs the API, admin portal, patient portal, doctor portal, and Vitals Portal as separate containers. It does not start the Aspire AppHost; use the AppHost run command above for Aspire orchestration.

```powershell
docker compose -f deploy/docker-compose.yml up --build --detach
docker compose -f deploy/docker-compose.yml down --volumes --remove-orphans
```

The local endpoints are `http://localhost:5001` (API), `http://localhost:5000` (admin portal), `http://localhost:5005` (patient portal), `http://localhost:5006` (doctor portal), and `http://localhost:5007` (Vitals Portal). GitHub Actions builds these images and checks that their HTTP endpoints respond.
