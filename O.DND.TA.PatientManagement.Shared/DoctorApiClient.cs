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
