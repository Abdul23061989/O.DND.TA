using Aspire.Hosting;
using System;

// Aspire Dashboard runs on 5002 by default
// Do NOT set ASPNETCORE_URLS globally - let each project configure its own port

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL")))
{
    Environment.SetEnvironmentVariable("ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL", "http://localhost:18888");
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPIRE_ALLOW_UNSECURED_TRANSPORT")))
{
    Environment.SetEnvironmentVariable("ASPIRE_ALLOW_UNSECURED_TRANSPORT", "true");
}

// Default local DB connection string for developers (can be overridden via environment)
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("Database__ConnectionString")))
{
    Environment.SetEnvironmentVariable("Database__ConnectionString", "Server=(localdb)\\MSSQLLocalDB;Database=O_DND_TA;Trusted_Connection=True;MultipleActiveResultSets=true;");
}

Environment.SetEnvironmentVariable("ASPNETCORE_URLS", "http://localhost:5002");

var builder = DistributedApplication.CreateBuilder(args);

var CACHE = builder.AddRedis("CACHE");

// Admin API
var API = builder.AddDotnetProject("admin-api", "../O.DND.TA.PatientManagement.Api/O.DND.TA.PatientManagement.Api.csproj")
    .WithHttpEndpoint()
    .WithExternalHttpEndpoints()
    .WithEnvironment("ASPNETCORE_URLS", "http://localhost:5000")
    .WithReference(CACHE)
    .WaitFor(CACHE);

// Admin Portal UI
builder.AddDotnetProject("admin-ui", "../O.DND.TA.PatientManagement/O.DND.TA.PatientManagement.csproj")
    .WithHttpEndpoint()
    .WithExternalHttpEndpoints()
    .WithReference(API)
    .WaitFor(API)
    .WithReference(CACHE)
    .WaitFor(CACHE)
    .WithEnvironment("PatientPortalUrl", "http://localhost:5005/");

// Patient Portal
builder.AddDotnetProject("patient-portal", "../O.DND.TA.PatientPortal/O.DND.TA.PatientPortal.csproj")
    .WithHttpEndpoint()
    .WithExternalHttpEndpoints()
    .WithReference(API)
    .WaitFor(API)
    .WithReference(CACHE)
    .WaitFor(CACHE)
    .WithEnvironment("ASPNETCORE_URLS", "http://localhost:5005")
    .WithEnvironment("ApiUrl", "http://localhost:5000");

builder.Build().Run();
