FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["O.DND.TA.PatientManagement.Api/O.DND.TA.PatientManagement.Api.csproj", "O.DND.TA.PatientManagement.Api/"]
COPY ["O.DND.TA.PatientManagement.Shared/O.DND.TA.PatientManagement.Shared.csproj", "O.DND.TA.PatientManagement.Shared/"]
RUN dotnet restore "O.DND.TA.PatientManagement.Api/O.DND.TA.PatientManagement.Api.csproj"
COPY . .
WORKDIR /src/O.DND.TA.PatientManagement.Api
RUN dotnet publish "O.DND.TA.PatientManagement.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
EXPOSE 80
ENTRYPOINT ["dotnet", "O.DND.TA.PatientManagement.Api.dll"]
