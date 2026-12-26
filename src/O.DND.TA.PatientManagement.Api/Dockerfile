FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY ["global.json", "./"]
COPY ["src/O.DND.TA.PatientManagement.Api/O.DND.TA.PatientManagement.Api.csproj", "src/O.DND.TA.PatientManagement.Api/"]
COPY ["src/O.DND.TA.Database/O.DND.TA.Database.csproj", "src/O.DND.TA.Database/"]
COPY ["src/O.DND.TA.PatientManagement.Shared/O.DND.TA.PatientManagement.Shared.csproj", "src/O.DND.TA.PatientManagement.Shared/"]
COPY ["src/O.DND.TA.PatientManagement.ServiceDefaults/O.DND.TA.PatientManagement.ServiceDefaults.csproj", "src/O.DND.TA.PatientManagement.ServiceDefaults/"]
# Add DesignSystem (and any other referenced .csproj files) here:
COPY ["src/O.DND.TA.DesignSystem/O.DND.TA.DesignSystem.csproj", "src/O.DND.TA.DesignSystem/"]
RUN dotnet restore "src/O.DND.TA.PatientManagement.Api/O.DND.TA.PatientManagement.Api.csproj"
COPY . .
WORKDIR /src/src/O.DND.TA.PatientManagement.Api
RUN dotnet publish "O.DND.TA.PatientManagement.Api.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "O.DND.TA.PatientManagement.Api.dll"]
