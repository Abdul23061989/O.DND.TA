@echo off
pushd "%~dp0.."
set "Database__ConnectionString=Server=localhost,1433;User Id=sa;Password=Odndta@2026;TrustServerCertificate=True;"
dotnet run --project src\O.DND.TA.DataMigrator --no-build
set "result=%errorlevel%"
popd
exit /b %result%
