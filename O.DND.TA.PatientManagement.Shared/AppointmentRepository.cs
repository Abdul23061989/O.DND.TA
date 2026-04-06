using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public class AppointmentRepository
{
    private static readonly object _lock = new();
    private readonly List<Appointment> _appointments;
    private readonly string _dataFilePath;

    public AppointmentRepository()
    {
        var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "O.DND.TA");
        Directory.CreateDirectory(dataFolder);
        _dataFilePath = Path.Combine(dataFolder, "appointments.json");
        _appointments = LoadAppointments();
    }

    public IEnumerable<Appointment> GetAll()
    {
        Refresh();
        return _appointments;
    }

    public Appointment? GetById(string id)
    {
        Refresh();
        return _appointments.SingleOrDefault(a => a.Id == id);
    }

    public void Add(Appointment appointment)
    {
        Refresh();
        appointment.Id = GenerateId();
        _appointments.Add(appointment);
        SaveAppointments();
    }

    public void Delete(string id)
    {
        Refresh();
        var existing = GetById(id);
        if (existing is null) return;

        _appointments.Remove(existing);
        SaveAppointments();
    }

    public void Update(Appointment appointment)
    {
        Refresh();
        var existing = GetById(appointment.Id);
        if (existing is null) return;

        var index = _appointments.IndexOf(existing);
        if (index != -1)
        {
            _appointments[index] = appointment;
            SaveAppointments();
        }
    }

    private List<Appointment> LoadAppointments()
    {
        lock (_lock)
        {
            if (!File.Exists(_dataFilePath))
            {
                SaveAppointments(new List<Appointment>());
                return new List<Appointment>();
            }

            try
            {
                var json = File.ReadAllText(_dataFilePath);
                return JsonSerializer.Deserialize<List<Appointment>>(json) ?? new List<Appointment>();
            }
            catch
            {
                return new List<Appointment>();
            }
        }
    }

    private void SaveAppointments(List<Appointment>? appointments = null)
    {
        lock (_lock)
        {
            var content = JsonSerializer.Serialize(appointments ?? _appointments, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_dataFilePath, content);
        }
    }

    private void Refresh()
    {
        var latest = LoadAppointments();
        _appointments.Clear();
        _appointments.AddRange(latest);
    }

    private static string GenerateId()
    {
        return Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
    }
}
