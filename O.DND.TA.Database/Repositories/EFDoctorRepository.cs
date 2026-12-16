using System;
using System.Collections.Generic;
using System.Linq;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.Database.Models;

namespace O.DND.TA.Database.Repositories;

public class EFDoctorRepository : IDoctorRepository
{
    private readonly AppDbContext _db;

    public EFDoctorRepository(AppDbContext db)
    {
        _db = db;
    }

    public IEnumerable<Doctor> GetAll()
    {
        return _db.Doctors.ToList();
    }

    public Doctor? GetById(string id)
    {
        return _db.Doctors.SingleOrDefault(d => d.Id == id);
    }

    public void Add(Doctor doctor)
    {
        if (string.IsNullOrWhiteSpace(doctor.Id))
            doctor.Id = GenerateId();
        _db.Doctors.Add(doctor);
        _db.SaveChanges();
    }

    public bool Exists(Doctor doctor)
    {
        var normalizedFirstName = doctor.FirstName.Trim().ToLowerInvariant();
        var normalizedLastName = doctor.LastName.Trim().ToLowerInvariant();
        var normalizedGender = doctor.Gender.Trim().ToLowerInvariant();
        var normalizedId = doctor.IdentificationNumber.Trim().ToLowerInvariant();
        var normalizedIdType = doctor.IdType.Trim().ToLowerInvariant();

        return _db.Doctors.Any(d =>
            (d.FirstName.Trim().ToLowerInvariant() == normalizedFirstName &&
             d.LastName.Trim().ToLowerInvariant() == normalizedLastName &&
             d.DateOfBirth == doctor.DateOfBirth &&
             d.Gender.Trim().ToLowerInvariant() == normalizedGender) ||
            (d.IdentificationNumber.Trim().ToLowerInvariant() == normalizedId &&
             d.IdType.Trim().ToLowerInvariant() == normalizedIdType));
    }

    public void Update(Doctor doctor)
    {
        var existing = _db.Doctors.SingleOrDefault(d => d.Id == doctor.Id);
        if (existing is null) return;
        _db.Entry(existing).CurrentValues.SetValues(doctor);
        _db.SaveChanges();
    }

    public void Delete(string id)
    {
        var existing = _db.Doctors.SingleOrDefault(d => d.Id == id);
        if (existing is null) return;
        _db.Doctors.Remove(existing);
        _db.SaveChanges();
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
