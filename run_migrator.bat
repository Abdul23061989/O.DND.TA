@echo off
set "Database__ConnectionString=Server=localhost,1433;User Id=sa;Password=Odndta@2026;TrustServerCertificate=True;"
dotnet run --project O.DND.TA.DataMigrator --no-build
