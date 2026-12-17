using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public class DoctorRepository : IDoctorRepository
{
    private static readonly object _lock = new();
    private readonly List<Doctor> _doctors;
    private readonly string _dataFilePath;

    public DoctorRepository()
    {
        var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "O.DND.TA");
        Directory.CreateDirectory(dataFolder);
        _dataFilePath = Path.Combine(dataFolder, "doctors.json");
        _doctors = LoadDoctors();
    }

    public IEnumerable<Doctor> GetAll()
    {
        Refresh();
        return _doctors;
    }

    public Doctor? GetById(string id)
    {
        Refresh();
        return _doctors.SingleOrDefault(d => d.Id == id);
    }

    public void Add(Doctor doctor)
    {
        Refresh();
        doctor.Id = GenerateId();
        _doctors.Add(doctor);
        SaveDoctors();
    }

    public bool Exists(Doctor doctor)
    {
        Refresh();
        var normalizedFirstName = doctor.FirstName.Trim().ToLowerInvariant();
        var normalizedLastName = doctor.LastName.Trim().ToLowerInvariant();
        var normalizedGender = doctor.Gender.Trim().ToLowerInvariant();
        var normalizedId = doctor.IdentificationNumber.Trim().ToLowerInvariant();
        var normalizedIdType = doctor.IdType.Trim().ToLowerInvariant();

        return _doctors.Any(d =>
            (d.FirstName.Trim().ToLowerInvariant() == normalizedFirstName &&
             d.LastName.Trim().ToLowerInvariant() == normalizedLastName &&
             d.DateOfBirth == doctor.DateOfBirth &&
             d.Gender.Trim().ToLowerInvariant() == normalizedGender) ||
            (d.IdentificationNumber.Trim().ToLowerInvariant() == normalizedId && 
             d.IdType.Trim().ToLowerInvariant() == normalizedIdType));
    }

    public void Update(Doctor doctor)
    {
        Refresh();
        var existing = GetById(doctor.Id);
        if (existing is null) return;

        existing.FirstName = doctor.FirstName;
        existing.LastName = doctor.LastName;
        existing.DateOfBirth = doctor.DateOfBirth;
        existing.Gender = doctor.Gender;
        existing.IdType = doctor.IdType;
        existing.IdentificationNumber = doctor.IdentificationNumber;
        existing.CountryCode = doctor.CountryCode;
        existing.PhoneNumber = doctor.PhoneNumber;
        existing.LicenseNumber = doctor.LicenseNumber;
        existing.DoctorType = doctor.DoctorType;
        existing.ProfileImageUrl = doctor.ProfileImageUrl;
        SaveDoctors();
    }

    public void Delete(string id)
    {
        Refresh();
        var existing = GetById(id);
        if (existing is null) return;
        _doctors.Remove(existing);
        SaveDoctors();
    }

    private List<Doctor> LoadDoctors()
    {
        lock (_lock)
        {
            if (!File.Exists(_dataFilePath))
            {
                var initialDoctors = new List<Doctor>();
                SaveDoctors(initialDoctors);
                return initialDoctors;
            }

            try
            {
                var text = File.ReadAllText(_dataFilePath);
                var doctors = JsonSerializer.Deserialize<List<Doctor>>(text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return doctors ?? new List<Doctor>();
            }
            catch
            {
                return new List<Doctor>();
            }
        }
    }

    private void SaveDoctors(List<Doctor>? doctors = null)
    {
        lock (_lock)
        {
            var listToSave = doctors ?? _doctors;
            var json = JsonSerializer.Serialize(listToSave, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_dataFilePath, json);
        }
    }

    private void Refresh()
    {
        lock (_lock)
        {
            _doctors.Clear();
            _doctors.AddRange(LoadDoctors());
        }
    }

    private static string GenerateId()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        var part1 = new string(Enumerable.Range(0, 8).Select(_ => chars[random.Next(chars.Length)]).ToArray());
        var part2 = new string(Enumerable.Range(0, 8).Select(_ => chars[random.Next(chars.Length)]).ToArray());
        return $"DOC-{part1}-{part2}";
    }
}
