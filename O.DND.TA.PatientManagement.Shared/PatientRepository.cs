using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public class PatientRepository : IPatientRepository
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
        existing.ProfileImageUrl = patient.ProfileImageUrl;
        existing.Email = patient.Email;
        existing.Occupation = patient.Occupation;
        existing.CountryCode = patient.CountryCode;
        existing.PhoneNumber = patient.PhoneNumber;

        // Address fields
        existing.AddressStreet1 = patient.AddressStreet1;
        existing.AddressStreet2 = patient.AddressStreet2;
        existing.AddressCity = patient.AddressCity;
        existing.AddressState = patient.AddressState;
        existing.AddressPincode = patient.AddressPincode;
        existing.Landmark = patient.Landmark;

        // Personal info
        existing.MaritalStatus = patient.MaritalStatus;
        existing.NumberOfChildren = patient.NumberOfChildren;

        // Insurance
        existing.InsuranceCompanyName = patient.InsuranceCompanyName;
        existing.InsurancePolicyNumber = patient.InsurancePolicyNumber;

        // Emergency Contact Details
        existing.EmergencyContactFirstName = patient.EmergencyContactFirstName;
        existing.EmergencyContactLastName = patient.EmergencyContactLastName;
        existing.RelationshipWithPatient = patient.RelationshipWithPatient;
        existing.Country = patient.Country;
        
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
                    new Patient { Id = "100000000001", FirstName = "Alice", LastName = "Johnson", DateOfBirth = new DateOnly(1988, 1, 1), Gender = "Female", IdType = "Passport", IdentificationNumber = "P123456", CountryCode = "+1", PhoneNumber = "1234567890", ParentGuardianFirstName = "John", ParentGuardianLastName = "Johnson", RelationshipWithPatient = "Father" },
                    new Patient { Id = "100000000002", FirstName = "Miguel", LastName = "Santos", DateOfBirth = new DateOnly(1972, 1, 1), Gender = "Male", IdType = "Aadhar", IdentificationNumber = "123456789012", CountryCode = "+91", PhoneNumber = "9876543210" }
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
        const string chars = "0123456789";
        var random = new Random();
        var id = new string(Enumerable.Range(0, 12).Select(_ => chars[random.Next(chars.Length)]).ToArray());
        return id;
    }
}
