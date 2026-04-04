FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["O.DND.TA.PatientManagement/O.DND.TA.PatientManagement.csproj", "O.DND.TA.PatientManagement/"]
RUN dotnet restore "O.DND.TA.PatientManagement/O.DND.TA.PatientManagement.csproj"
COPY . .
WORKDIR /src/O.DND.TA.PatientManagement
RUN dotnet publish "O.DND.TA.PatientManagement.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
EXPOSE 80
ENTRYPOINT ["dotnet", "O.DND.TA.PatientManagement.dll"]
