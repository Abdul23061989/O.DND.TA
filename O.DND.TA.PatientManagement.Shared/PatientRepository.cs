using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public class PatientRepository
{
    private static readonly object _lock = new();
    private readonly List<Patient> _patients;
    private readonly string _dataFilePath;

    public PatientRepository()
    {
        var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "O.DND.TA");
        Directory.CreateDirectory(dataFolder);
        _dataFilePath = Path.Combine(dataFolder, "patients.json");
        _patients = LoadPatients();
    }

    public IEnumerable<Patient> GetAll()
    {
        Refresh();
        return _patients;
    }

    public Patient? GetById(string id)
    {
        Refresh();
        return _patients.SingleOrDefault(p => p.Id == id);
    }

    public void Add(Patient patient)
    {
        Refresh();
        patient.Id = GenerateId();
        _patients.Add(patient);
        SavePatients();
    }

    public bool Exists(Patient patient)
    {
        Refresh();
        var normalizedFirstName = patient.FirstName.Trim().ToLowerInvariant();
        var normalizedLastName = patient.LastName.Trim().ToLowerInvariant();
        var normalizedGender = patient.Gender.Trim().ToLowerInvariant();
        var normalizedId = patient.IdentificationNumber.Trim().ToLowerInvariant();
        var normalizedIdType = patient.IdType.Trim().ToLowerInvariant();

        return _patients.Any(p =>
            (p.FirstName.Trim().ToLowerInvariant() == normalizedFirstName &&
             p.LastName.Trim().ToLowerInvariant() == normalizedLastName &&
             p.DateOfBirth == patient.DateOfBirth &&
             p.Gender.Trim().ToLowerInvariant() == normalizedGender) ||
            (p.IdentificationNumber.Trim().ToLowerInvariant() == normalizedId && 
             p.IdType.Trim().ToLowerInvariant() == normalizedIdType));
    }

    public void Update(Patient patient)
    {
        Refresh();
        var existing = GetById(patient.Id);
        if (existing is null) return;

        existing.FirstName = patient.FirstName;
        existing.LastName = patient.LastName;
        existing.DateOfBirth = patient.DateOfBirth;
        existing.Gender = patient.Gender;
        existing.IdType = patient.IdType;
        existing.IdentificationNumber = patient.IdentificationNumber;
        existing.ParentGuardianFirstName = patient.ParentGuardianFirstName;
        existing.ParentGuardianLastName = patient.ParentGuardianLastName;
        existing.RelationshipWithPatient = patient.RelationshipWithPatient;
        SavePatients();
    }

    public void Delete(string id)
    {
        Refresh();
        var existing = GetById(id);
        if (existing is null) return;
        _patients.Remove(existing);
        SavePatients();
    }

    private List<Patient> LoadPatients()
    {
        lock (_lock)
        {
            if (!File.Exists(_dataFilePath))
            {
                var initialPatients = new List<Patient>
                {
                    new Patient { Id = "A1B2C3D4-M3N4O5P6", FirstName = "Alice", LastName = "Johnson", DateOfBirth = new DateOnly(1988, 1, 1), Gender = "Female", IdType = "Passport", IdentificationNumber = "P123456", ParentGuardianFirstName = "John", ParentGuardianLastName = "Johnson", RelationshipWithPatient = "Father" },
                    new Patient { Id = "E5F6G7H8-Q7R8S9T0", FirstName = "Miguel", LastName = "Santos", DateOfBirth = new DateOnly(1972, 1, 1), Gender = "Male", IdType = "Aadhar", IdentificationNumber = "123456789012" }
                };

                SavePatients(initialPatients);
                return initialPatients;
            }

            try
            {
                var text = File.ReadAllText(_dataFilePath);
                var patients = JsonSerializer.Deserialize<List<Patient>>(text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return patients ?? new List<Patient>();
            }
            catch
            {
                return new List<Patient>();
            }
        }
    }

    private void SavePatients(List<Patient>? patients = null)
    {
        lock (_lock)
        {
            var listToSave = patients ?? _patients;
            var json = JsonSerializer.Serialize(listToSave, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_dataFilePath, json);
        }
    }

    private void Refresh()
    {
        lock (_lock)
        {
            _patients.Clear();
            _patients.AddRange(LoadPatients());
        }
    }

    private static string GenerateId()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        var part1 = new string(Enumerable.Range(0, 8).Select(_ => chars[random.Next(chars.Length)]).ToArray());
        var part2 = new string(Enumerable.Range(0, 8).Select(_ => chars[random.Next(chars.Length)]).ToArray());
        return $"{part1}-{part2}";
    }
}
