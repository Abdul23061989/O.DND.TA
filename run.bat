@echo off
setlocal
pushd "%~dp0"

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\stop-local-apps.ps1"
if errorlevel 1 goto :failed

dotnet clean src\O.DND.TA.sln
if errorlevel 1 goto :failed

dotnet restore src\O.DND.TA.sln --no-cache
if errorlevel 1 goto :failed

dotnet build src\O.DND.TA.sln --no-restore
if errorlevel 1 goto :failed

dotnet run --project src\O.DND.TA.PatientManagement.AppHost\apphost.csproj
set "result=%errorlevel%"
popd
exit /b %result%

:failed
set "result=%errorlevel%"
popd
exit /b %result%
