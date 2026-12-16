dotnet clean
dotnet restore --no-cache
dotnet build
dotnet run --project O.DND.TA.PatientManagement.AppHost/apphost.csproj