FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["O.DND.TA.PatientManagement.AppHost/apphost.csproj", "O.DND.TA.PatientManagement.AppHost/"]
COPY ["O.DND.TA.PatientManagement.Api/O.DND.TA.PatientManagement.Api.csproj", "O.DND.TA.PatientManagement.Api/"]
COPY ["O.DND.TA.PatientManagement/O.DND.TA.PatientManagement.csproj", "O.DND.TA.PatientManagement/"]
COPY ["O.DND.TA.PatientManagement.ServiceDefaults/O.DND.TA.PatientManagement.ServiceDefaults.csproj", "O.DND.TA.PatientManagement.ServiceDefaults/"]
COPY ["O.DND.TA.PatientManagement.Shared/O.DND.TA.PatientManagement.Shared.csproj", "O.DND.TA.PatientManagement.Shared/"]
RUN dotnet restore "O.DND.TA.PatientManagement.AppHost/apphost.csproj"
COPY . .
WORKDIR /src/O.DND.TA.PatientManagement.AppHost
RUN dotnet publish "apphost.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
EXPOSE 5002
ENTRYPOINT ["dotnet", "O.DND.TA.PatientManagement.AppHost.dll"]
