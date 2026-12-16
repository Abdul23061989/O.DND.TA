using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using System;

var isCodespaces = string.Equals(
    Environment.GetEnvironmentVariable("CODESPACES"),
    "true",
    StringComparison.OrdinalIgnoreCase);
var codespaceName = Environment.GetEnvironmentVariable("CODESPACE_NAME");
var forwardingDomain = Environment.GetEnvironmentVariable("GITHUB_CODESPACES_PORT_FORWARDING_DOMAIN");
var serviceHost = isCodespaces ? "0.0.0.0" : "localhost";

if (isCodespaces)
{
    Environment.SetEnvironmentVariable("ASPNETCORE_URLS", "http://0.0.0.0:18888");
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPIRE_ALLOW_UNSECURED_TRANSPORT")))
{
    Environment.SetEnvironmentVariable("ASPIRE_ALLOW_UNSECURED_TRANSPORT", "true");
}

var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject(
        "admin-api",
        "../O.DND.TA.PatientManagement.Api/O.DND.TA.PatientManagement.Api.csproj")
    .WithHttpEndpoint(port: 5111, targetPort: 51111, name: "http")
    .WithExternalHttpEndpoints()
    .WithEnvironment("ASPNETCORE_URLS", $"http://{serviceHost}:51111");

var patientPortal = builder.AddDotnetProject(
        "patient-portal",
        "../O.DND.TA.PatientPortal/O.DND.TA.PatientPortal.csproj")
    .WithHttpEndpoint(port: 5115, targetPort: 51115, name: "http")
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("ASPNETCORE_URLS", $"http://{serviceHost}:51115")
    .WithEnvironment("ApiUrl", api.GetEndpoint("http"));

var adminUi = builder.AddDotnetProject(
        "admin-ui",
        "../O.DND.TA.PatientManagement/O.DND.TA.PatientManagement.csproj")
    .WithHttpEndpoint(port: 5110, targetPort: 51110, name: "http")
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("ASPNETCORE_URLS", $"http://{serviceHost}:51110")
    .WithEnvironment("ApiUrl", api.GetEndpoint("http"))
    .WithEnvironment("PatientPortalUrl", patientPortal.GetEndpoint("http"));

ConfigureCodespacesUrls(api);
ConfigureCodespacesUrls(adminUi);
ConfigureCodespacesUrls(patientPortal);

builder.Build().Run();

void ConfigureCodespacesUrls<T>(IResourceBuilder<T> resource) where T : IResource
{
    if (string.IsNullOrWhiteSpace(codespaceName) || string.IsNullOrWhiteSpace(forwardingDomain))
    {
        return;
    }

    resource.WithUrls(context =>
    {
        foreach (var url in context.Urls)
        {
            if (url.Endpoint is null || !Uri.TryCreate(url.Url, UriKind.Absolute, out var address))
            {
                continue;
            }

            var forwardedHost = $"{codespaceName}-{address.Port}.{forwardingDomain}";
            url.Url = new UriBuilder(address)
            {
                Scheme = "https",
                Host = forwardedHost,
                Port = -1
            }.Uri.AbsoluteUri;
        }
    });
}
