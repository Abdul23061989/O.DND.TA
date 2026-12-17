using System.Net.Http.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public class DoctorApiClient
{
    private readonly HttpClient _client;

    public DoctorApiClient(HttpClient client)
    {
        _client = client;
    }

    public async Task<List<Doctor>> GetAllAsync()
    {
        var doctors = await _client.GetFromJsonAsync<List<Doctor>>("api/doctors");
        return doctors ?? new List<Doctor>();
    }

    public async Task<Doctor?> GetByIdAsync(string id)
    {
        return await _client.GetFromJsonAsync<Doctor>($"api/GetDoctor/{id}");
    }

    public async Task<DoctorOtpRequestResponse> RequestOtpAsync(string identifier)
    {
        using var response = await _client.PostAsJsonAsync("api/doctors/request-otp", new DoctorOtpRequest
        {
            Identifier = identifier
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DoctorOtpRequestResponse>()
            ?? throw new InvalidOperationException("The OTP request returned an empty response.");
    }

    public async Task<DoctorLoginResponse> VerifyOtpAsync(string identifier, string otp)
    {
        using var response = await _client.PostAsJsonAsync("api/doctors/verify-otp", new DoctorOtpVerifyRequest
        {
            Identifier = identifier,
            Otp = otp
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DoctorLoginResponse>()
            ?? throw new InvalidOperationException("The OTP verification returned an empty response.");
    }

    public async Task RevokeSessionAsync(string sessionToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/doctors/logout");
        request.Headers.Add("X-Doctor-Session", sessionToken);
        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    public async Task<DoctorPatientDetails?> GetPatientDetailsAsync(
        string doctorId,
        string patientId,
        string sessionToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/appointments/doctor/{Uri.EscapeDataString(doctorId)}/patients/{Uri.EscapeDataString(patientId)}");
        request.Headers.Add("X-Doctor-Session", sessionToken);
        using var response = await _client.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DoctorPatientDetails>()
            ?? throw new InvalidOperationException("The patient details response was empty.");
    }

    public async Task<Doctor> CreateAsync(Doctor doctor)
    {
        var response = await _client.PostAsJsonAsync("api/PostDoctor", doctor);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Doctor>() ?? doctor;
    }

    public async Task UpdateAsync(string id, Doctor doctor)
    {
        var response = await _client.PutAsJsonAsync("api/UpdateDoctor", doctor);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteAsync(string id)
    {
        var response = await _client.DeleteAsync($"api/DeleteDoctor/{id}");
        response.EnsureSuccessStatusCode();
    }
}
