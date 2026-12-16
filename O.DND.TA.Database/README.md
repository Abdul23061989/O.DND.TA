Database project for O.DND.TA. Configure SQL Server connection via environment variable `Database__ConnectionString` or appsettings.json.

To apply migrations and create schema using LocalDB:

1. Open a Developer Command Prompt
2. Navigate to `O.DND.TA\O.DND.TA.Database`
3. Run `dotnet ef migrations add InitialCreate -s ..\O.DND.TA.PatientManagement.Api` (install EF tools if needed)
4. Run `dotnet ef database update -s ..\O.DND.TA.PatientManagement.Api`

Or, connect to LocalDB using SSMS: `(localdb)\\MSSQLLocalDB` and query the `O_DND_TA` database once migrations applied.