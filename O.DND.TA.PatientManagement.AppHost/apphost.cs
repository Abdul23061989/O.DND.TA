using Aspire.Hosting;
using System;

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    Environment.SetEnvironmentVariable("ASPNETCORE_URLS", "http://localhost:5002");
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL")))
{
    Environment.SetEnvironmentVariable("ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL", "http://localhost:18888");
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPIRE_ALLOW_UNSECURED_TRANSPORT")))
{
    Environment.SetEnvironmentVariable("ASPIRE_ALLOW_UNSECURED_TRANSPORT", "true");
}

var builder = DistributedApplication.CreateBuilder(args);

var CACHE = builder.AddRedis("CACHE");

var API = builder.AddProject<Projects.O_DND_TA_PatientManagement_Api>("API")
    .WithHttpsEndpoint()
    .WithReference(CACHE)
    .WaitFor(CACHE);

builder.AddProject<Projects.O_DND_TA_PatientManagement>("UI")
    .WithHttpsEndpoint()
    .WithReference(API)
    .WaitFor(API)
    .WithReference(CACHE)
    .WaitFor(CACHE);

builder.Build().Run();
