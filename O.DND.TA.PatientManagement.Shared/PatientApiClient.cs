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

    public async Task<Patient?> GetByIdAsync(string id)
    {
        var response = await _client.GetAsync($"api/GetPatient/{id}");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Patient>();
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

    public async Task<IEnumerable<Appointment>?> GetPatientAppointmentsAsync(string patientId)
    {
        try
        {
            var appointments = await _client.GetFromJsonAsync<List<Appointment>>($"api/appointments/{patientId}");
            return appointments ?? new List<Appointment>();
        }
        catch (Exception)
        {
            // If appointments endpoint fails, return empty list
            return new List<Appointment>();
        }
    }
}
