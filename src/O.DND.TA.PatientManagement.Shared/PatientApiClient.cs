using System.Net.Http.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public class PatientApiClient
{
    private readonly HttpClient _client;

    public PatientApiClient(HttpClient client)
    {
        _client = client;
    }

    public async Task<List<Patient>> GetAllAsync()
    {
        var patients = await _client.GetFromJsonAsync<List<Patient>>("api/patients");
        return patients ?? new List<Patient>();
    }

    public async Task<Patient?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var response = await _client.GetAsync($"api/GetPatient/{id}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Patient>(cancellationToken: cancellationToken);
    }

    public async Task<Patient> CreateAsync(Patient patient)
    {
        var response = await _client.PostAsJsonAsync("api/PostPatient", patient);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Patient>() ?? patient;
    }

    public async Task UpdateAsync(string id, Patient patient)
    {
        var response = await _client.PutAsJsonAsync("api/UpdatePatient", patient);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteAsync(string id)
    {
        var response = await _client.DeleteAsync($"api/DeletePatient/{id}");
        response.EnsureSuccessStatusCode();
    }

    public async Task<List<Appointment>> GetPatientAppointmentsAsync(string patientId)
    {
        var appointments = await _client.GetFromJsonAsync<List<Appointment>>(
            $"api/appointments/{Uri.EscapeDataString(patientId)}");
        return appointments ?? new List<Appointment>();
    }

    public async Task<List<Appointment>> GetDoctorAppointmentsAsync(string doctorId, string sessionToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/appointments/doctor/{Uri.EscapeDataString(doctorId)}");
        request.Headers.Add("X-Doctor-Session", sessionToken);
        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<Appointment>>() ?? new List<Appointment>();
    }
}
