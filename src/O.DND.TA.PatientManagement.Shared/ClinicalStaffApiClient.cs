using System.Net.Http.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public sealed class ClinicalStaffApiClient(HttpClient client)
{
    public Task<List<ClinicalStaffResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        GetAllAsync(null, cancellationToken);

    public async Task<List<ClinicalStaffResponse>> GetAllAsync(
        string? roles,
        CancellationToken cancellationToken = default)
    {
        var path = string.IsNullOrWhiteSpace(roles)
            ? "api/clinical-staff"
            : $"api/clinical-staff?roles={Uri.EscapeDataString(roles)}";
        return await client.GetFromJsonAsync<List<ClinicalStaffResponse>>(
            path,
            cancellationToken) ?? [];
    }

    public async Task<ClinicalStaffResponse> CreateAsync(
        CreateClinicalStaffRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await client.PostAsJsonAsync(
            "api/clinical-staff",
            request,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClinicalStaffResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The staff account response was empty.");
    }

    public async Task<ClinicalStaffResponse?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        using var response = await client.GetAsync(
            $"api/clinical-staff/{Uri.EscapeDataString(id)}",
            cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClinicalStaffResponse>(
            cancellationToken: cancellationToken);
    }

    public async Task<ClinicalStaffResponse> UpdateAsync(
        string id,
        UpdateClinicalStaffRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await client.PutAsJsonAsync(
            $"api/clinical-staff/{Uri.EscapeDataString(id)}",
            request,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClinicalStaffResponse>(
                cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The staff update response was empty.");
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        using var response = await client.DeleteAsync(
            $"api/clinical-staff/{Uri.EscapeDataString(id)}",
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public Task<ClinicalStaffOtpRequestResponse> RequestOtpAsync(
        string staffId,
        CancellationToken cancellationToken = default) =>
        RequestOtpAsync(staffId, null, cancellationToken);

    public async Task<ClinicalStaffOtpRequestResponse> RequestOtpAsync(
        string staffId,
        string? roles,
        CancellationToken cancellationToken = default)
    {
        var uri = string.IsNullOrWhiteSpace(roles)
            ? "api/clinical-staff/request-otp"
            : $"api/clinical-staff/request-otp?roles={Uri.EscapeDataString(roles)}";
        using var response = await client.PostAsJsonAsync(
            uri,
            new ClinicalStaffOtpRequest { StaffId = staffId },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClinicalStaffOtpRequestResponse>(
                cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The OTP response was empty.");
    }

    public Task<ClinicalStaffLoginResponse> VerifyOtpAsync(
        string staffId,
        string otp,
        CancellationToken cancellationToken = default) =>
        VerifyOtpAsync(staffId, otp, null, cancellationToken);

    public async Task<ClinicalStaffLoginResponse> VerifyOtpAsync(
        string staffId,
        string otp,
        string? roles,
        CancellationToken cancellationToken = default)
    {
        var uri = string.IsNullOrWhiteSpace(roles)
            ? "api/clinical-staff/verify-otp"
            : $"api/clinical-staff/verify-otp?roles={Uri.EscapeDataString(roles)}";
        using var response = await client.PostAsJsonAsync(
            uri,
            new ClinicalStaffOtpVerifyRequest { StaffId = staffId, Otp = otp },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClinicalStaffLoginResponse>(
                cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The staff login response was empty.");
    }

    public async Task RevokeSessionAsync(
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/clinical-staff/logout");
        request.Headers.Add("X-Vitals-Session", sessionToken);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
