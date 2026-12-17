using System.Net.Http.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public sealed class LabReportsApiClient(HttpClient client)
{
    public async Task<LabReportResponse> UploadAsync(
        string patientId,
        string title,
        string fileName,
        Stream file,
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/lab-reports");
        request.Headers.Add("X-Vitals-Session", sessionToken);

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(patientId), "PatientId");
        content.Add(new StringContent(title), "Title");
        content.Add(new StreamContent(file), "File", fileName);
        request.Content = content;

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LabReportResponse>(
                cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The lab report upload response was empty.");
    }

    public async Task<List<LabReportResponse>> GetPatientReportsAsync(
        string patientId,
        string portalKey,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/lab-reports/patients/{Uri.EscapeDataString(patientId)}");
        request.Headers.Add("X-Patient-Portal-Key", portalKey);

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<LabReportResponse>>(
                cancellationToken: cancellationToken) ?? [];
    }

    public async Task<HttpResponseMessage> DownloadAsync(
        string patientId,
        string reportId,
        string portalKey,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/lab-reports/patients/{Uri.EscapeDataString(patientId)}/{Uri.EscapeDataString(reportId)}/file");
        request.Headers.Add("X-Patient-Portal-Key", portalKey);
        return await client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
    }
}
