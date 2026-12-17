using System.Net.Http.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public sealed class PatientVitalsApiClient(HttpClient client)
{
    public async Task<List<Patient>> GetPatientsAsync(CancellationToken cancellationToken = default) =>
        await client.GetFromJsonAsync<List<Patient>>("api/patients", cancellationToken) ?? [];

    public async Task<List<Appointment>> GetAppointmentsAsync(CancellationToken cancellationToken = default) =>
        await client.GetFromJsonAsync<List<Appointment>>("api/appointments", cancellationToken) ?? [];

    public async Task<List<PatientVitalResponse>> GetPatientVitalsAsync(
        string patientId,
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateSessionRequest(
            HttpMethod.Get,
            $"api/vitals/patient/{Uri.EscapeDataString(patientId)}",
            sessionToken);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<PatientVitalResponse>>(
                cancellationToken: cancellationToken) ?? [];
    }

    public async Task<List<PatientVitalResponse>> GetPatientPortalVitalsAsync(
        string patientId,
        string portalKey,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/vitals/patient-portal/{Uri.EscapeDataString(patientId)}");
        request.Headers.Add("X-Patient-Portal-Key", portalKey);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<PatientVitalResponse>>(
                cancellationToken: cancellationToken) ?? [];
    }

    public async Task<PatientVitalResponse> GetByIdAsync(
        string vitalId,
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateSessionRequest(
            HttpMethod.Get,
            $"api/vitals/{Uri.EscapeDataString(vitalId)}",
            sessionToken);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PatientVitalResponse>(
                cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The vital record response was empty.");
    }

    public async Task<PatientVitalResponse> CreateAsync(
        CreatePatientVitalRequest vital,
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateSessionRequest(HttpMethod.Post, "api/vitals", sessionToken);
        request.Content = JsonContent.Create(vital);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PatientVitalResponse>(
                cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The vital record response was empty.");
    }

    public async Task<PatientVitalResponse> CorrectAsync(
        string vitalId,
        CorrectPatientVitalRequest correction,
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateSessionRequest(
            HttpMethod.Post,
            $"api/vitals/{Uri.EscapeDataString(vitalId)}/corrections",
            sessionToken);
        request.Content = JsonContent.Create(correction);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PatientVitalResponse>(
                cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The correction response was empty.");
    }

    private static HttpRequestMessage CreateSessionRequest(
        HttpMethod method,
        string uri,
        string sessionToken)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Add("X-Vitals-Session", sessionToken);
        return request;
    }
}
