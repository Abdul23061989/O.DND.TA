using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using System;
using System.Globalization;
using System.Security.Cryptography;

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
var clinicalStaffAdminKey = Environment.GetEnvironmentVariable("ClinicalStaffAdminKey")
    ?? Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
var patientPortalVitalsKey = Environment.GetEnvironmentVariable("PatientPortalVitalsKey")
    ?? Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
var patientPortalReportsKey = Environment.GetEnvironmentVariable("PatientPortalReportsKey")
    ?? Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

var api = ConfigureEndpoints(
        builder.AddDotnetProject(
            "admin-api",
            "../O.DND.TA.PatientManagement.Api/O.DND.TA.PatientManagement.Api.csproj"),
        httpPort: 5111,
        httpTargetPort: 51111,
        httpsPort: 7111,
        httpsTargetPort: 51121)
    .WithEnvironment("ASPNETCORE_URLS", GetServiceUrls(51111, 51121))
    .WithEnvironment("EnableDevelopmentOtp", "true")
    .WithEnvironment("ClinicalStaffAdminKey", clinicalStaffAdminKey)
    .WithEnvironment("PatientPortalVitalsKey", patientPortalVitalsKey)
    .WithEnvironment("PatientPortalReportsKey", patientPortalReportsKey);

var patientPortal = ConfigureEndpoints(
        builder.AddDotnetProject(
            "patient-portal",
            "../O.DND.TA.PatientPortal/O.DND.TA.PatientPortal.csproj"),
        httpPort: 5115,
        httpTargetPort: 51115,
        httpsPort: 7115,
        httpsTargetPort: 51125)
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("ASPNETCORE_URLS", GetServiceUrls(51115, 51125))
    .WithEnvironment("ApiUrl", GetApiEndpoint())
    .WithEnvironment("PatientPortalVitalsKey", patientPortalVitalsKey)
    .WithEnvironment("PatientPortalReportsKey", patientPortalReportsKey);

var doctorPortal = ConfigureEndpoints(
        builder.AddDotnetProject(
            "doctor-portal",
            "../O.DND.TA.DoctorPortal/O.DND.TA.DoctorPortal.csproj"),
        httpPort: 5116,
        httpTargetPort: 51116,
        httpsPort: 7116,
        httpsTargetPort: 51126)
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("ASPNETCORE_URLS", GetServiceUrls(51116, 51126))
    .WithEnvironment("ApiUrl", GetApiEndpoint());

var vitalsPortal = ConfigureEndpoints(
        builder.AddDotnetProject(
            "vitals-portal",
            "../O.DND.TA.VitalsPortal/O.DND.TA.VitalsPortal.csproj"),
        httpPort: 5117,
        httpTargetPort: 51117,
        httpsPort: 7117,
        httpsTargetPort: 51127)
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("ASPNETCORE_URLS", GetServiceUrls(51117, 51127))
    .WithEnvironment("ApiUrl", GetApiEndpoint());

var labReportsPortal = ConfigureEndpoints(
        builder.AddDotnetProject(
            "lab-reports-portal",
            "../O.DND.TA.LabReportsPortal/O.DND.TA.LabReportsPortal.csproj"),
        httpPort: 5118,
        httpTargetPort: 51118,
        httpsPort: 7118,
        httpsTargetPort: 51128)
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("ASPNETCORE_URLS", GetServiceUrls(51118, 51128))
    .WithEnvironment("ApiUrl", GetApiEndpoint());

var adminUi = ConfigureEndpoints(
        builder.AddDotnetProject(
            "admin-ui",
            "../O.DND.TA.PatientManagement/O.DND.TA.PatientManagement.csproj"),
        httpPort: 5110,
        httpTargetPort: 51110,
        httpsPort: 7110,
        httpsTargetPort: 51120)
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("ASPNETCORE_URLS", GetServiceUrls(51110, 51120))
    .WithEnvironment("ApiUrl", GetApiEndpoint())
    .WithEnvironment("ClinicalStaffAdminKey", clinicalStaffAdminKey);

ConfigurePublicUrl(adminUi, "LabReportsPortalUrl", labReportsPortal, 5118);
ConfigurePublicUrl(adminUi, "PatientPortalUrl", patientPortal, 5115);
ConfigurePublicUrl(adminUi, "DoctorPortalUrl", doctorPortal, 5116);
ConfigurePublicUrl(adminUi, "VitalsPortalUrl", vitalsPortal, 5117);

ConfigureCodespacesUrls(api);
ConfigureCodespacesUrls(adminUi);
ConfigureCodespacesUrls(patientPortal);
ConfigureCodespacesUrls(doctorPortal);
ConfigureCodespacesUrls(vitalsPortal);
ConfigureCodespacesUrls(labReportsPortal);

builder.Build().Run();

IResourceBuilder<DotnetProjectResource> ConfigureEndpoints(
    IResourceBuilder<DotnetProjectResource> resource,
    int httpPort,
    int httpTargetPort,
    int httpsPort,
    int httpsTargetPort)
{
    resource.WithHttpEndpoint(port: httpPort, targetPort: httpTargetPort, name: "http");
    if (!isCodespaces)
    {
        resource.WithHttpsEndpoint(port: httpsPort, targetPort: httpsTargetPort, name: "https");
    }

    return resource.WithExternalHttpEndpoints();
}

string GetServiceUrls(int httpTargetPort, int httpsTargetPort)
{
    var httpUrl = $"http://{serviceHost}:{httpTargetPort}";
    return isCodespaces ? httpUrl : $"{httpUrl};https://{serviceHost}:{httpsTargetPort}";
}

EndpointReference GetApiEndpoint() => api.GetEndpoint(isCodespaces ? "http" : "https");

void ConfigurePublicUrl(
    IResourceBuilder<DotnetProjectResource> target,
    string setting,
    IResourceBuilder<DotnetProjectResource> resource,
    int httpPort)
{
    if (isCodespaces && !string.IsNullOrWhiteSpace(codespaceName) &&
        !string.IsNullOrWhiteSpace(forwardingDomain))
    {
        var publicUrl = $"https://{codespaceName}-{httpPort.ToString(CultureInfo.InvariantCulture)}.{forwardingDomain}";
        target.WithEnvironment(setting, publicUrl);
        return;
    }

    target.WithEnvironment(setting, resource.GetEndpoint(isCodespaces ? "http" : "https"));
}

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
