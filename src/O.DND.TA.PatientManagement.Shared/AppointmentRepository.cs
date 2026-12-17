using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public class AppointmentRepository : IAppointmentRepository
{
    private static readonly object _lock = new();
    private readonly List<Appointment> _appointments;
    private readonly string _dataFilePath;
    private DateTime _lastLoadUtc = DateTime.MinValue;
    private readonly TimeSpan _refreshInterval = TimeSpan.FromSeconds(5);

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
                // Ensure file exists but write asynchronously so constructor doesn't block on I/O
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
        // Serialize and write under lock to ensure persistence is visible to callers immediately
        string content;
        lock (_lock)
        {
            content = JsonSerializer.Serialize(appointments ?? _appointments, new JsonSerializerOptions { WriteIndented = true });
            try
            {
                File.WriteAllText(_dataFilePath, content);
            }
            catch
            {
                // Best-effort write; swallow to avoid crashing calling thread
            }
        }
    }

    private void Refresh()
    {
        // Avoid constantly re-reading file on every call; only reload when file changed or after interval
        try
        {
            var fileTime = File.Exists(_dataFilePath) ? File.GetLastWriteTimeUtc(_dataFilePath) : DateTime.MinValue;
            if (_lastLoadUtc != DateTime.MinValue && (DateTime.UtcNow - _lastLoadUtc) < _refreshInterval && fileTime <= _lastLoadUtc)
            {
                return; // recent enough and file hasn't changed
            }

            var latest = LoadAppointments();
            _appointments.Clear();
            _appointments.AddRange(latest);
            _lastLoadUtc = DateTime.UtcNow;
        }
        catch
        {
            // Ignore refresh errors and keep current in-memory list
        }
    }

    private static string GenerateId()
    {
        return Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
    }
}
