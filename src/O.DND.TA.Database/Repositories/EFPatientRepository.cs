using System;
using System.Collections.Generic;
using System.Linq;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.Database.Models;

namespace O.DND.TA.Database.Repositories;

public class EFPatientRepository : IPatientRepository
{
    private readonly AppDbContext _db;

    public EFPatientRepository(AppDbContext db)
    {
        _db = db;
    }

    public IEnumerable<Patient> GetAll()
    {
        return _db.Patients.ToList();
    }

    public Patient? GetById(string id)
    {
        return _db.Patients.SingleOrDefault(p => p.Id == id);
    }

    public void Add(Patient patient)
    {
        if (string.IsNullOrWhiteSpace(patient.Id))
            patient.Id = GenerateId();
        _db.Patients.Add(patient);
        _db.SaveChanges();
    }

    public bool Exists(Patient patient)
    {
        var normalizedFirstName = patient.FirstName.Trim().ToLowerInvariant();
        var normalizedLastName = patient.LastName.Trim().ToLowerInvariant();
        var normalizedGender = patient.Gender.Trim().ToLowerInvariant();
        var normalizedId = patient.IdentificationNumber.Trim().ToLowerInvariant();
        var normalizedIdType = patient.IdType.Trim().ToLowerInvariant();

        return _db.Patients.Any(p =>
            (p.FirstName.Trim().ToLowerInvariant() == normalizedFirstName &&
             p.LastName.Trim().ToLowerInvariant() == normalizedLastName &&
             p.DateOfBirth == patient.DateOfBirth &&
             p.Gender.Trim().ToLowerInvariant() == normalizedGender) ||
            (p.IdentificationNumber.Trim().ToLowerInvariant() == normalizedId &&
             p.IdType.Trim().ToLowerInvariant() == normalizedIdType));
    }

    public void Update(Patient patient)
    {
        var existing = _db.Patients.SingleOrDefault(p => p.Id == patient.Id);
        if (existing is null) return;
        _db.Entry(existing).CurrentValues.SetValues(patient);
        _db.SaveChanges();
    }

    public void Delete(string id)
    {
        var existing = _db.Patients.SingleOrDefault(p => p.Id == id);
        if (existing is null) return;
        _db.Patients.Remove(existing);
        _db.SaveChanges();
    }

    private static string GenerateId()
    {
        const string chars = "0123456789";
        var random = new Random();
        var id = new string(Enumerable.Range(0, 12).Select(_ => chars[random.Next(chars.Length)]).ToArray());
        return id;
    }
}
