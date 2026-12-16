FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY ["global.json", "./"]
COPY ["O.DND.TA.PatientManagement/O.DND.TA.PatientManagement.csproj", "O.DND.TA.PatientManagement/"]
COPY ["O.DND.TA.PatientManagement.Shared/O.DND.TA.PatientManagement.Shared.csproj", "O.DND.TA.PatientManagement.Shared/"]
COPY ["O.DND.TA.PatientManagement.ServiceDefaults/O.DND.TA.PatientManagement.ServiceDefaults.csproj", "O.DND.TA.PatientManagement.ServiceDefaults/"]
RUN dotnet restore "O.DND.TA.PatientManagement/O.DND.TA.PatientManagement.csproj"
COPY . .
WORKDIR /src/O.DND.TA.PatientManagement
RUN dotnet publish "O.DND.TA.PatientManagement.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "O.DND.TA.PatientManagement.dll"]
