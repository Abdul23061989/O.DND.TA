using System;
using System.Collections.Generic;
using System.Linq;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.Database.Models;

namespace O.DND.TA.Database.Repositories;

public class EFAppointmentRepository : IAppointmentRepository
{
    private readonly AppDbContext _db;

    public EFAppointmentRepository(AppDbContext db)
    {
        _db = db;
    }

    public IEnumerable<Appointment> GetAll()
    {
        return _db.Appointments.AsQueryable().ToList();
    }

    public Appointment? GetById(string id)
    {
        return _db.Appointments.SingleOrDefault(a => a.Id == id);
    }

    public void Add(Appointment appointment)
    {
        if (string.IsNullOrWhiteSpace(appointment.Id))
            appointment.Id = GenerateId();
        _db.Appointments.Add(appointment);
        _db.SaveChanges();
    }

    public void Update(Appointment appointment)
    {
        var existing = _db.Appointments.SingleOrDefault(a => a.Id == appointment.Id);
        if (existing is null) return;
        _db.Entry(existing).CurrentValues.SetValues(appointment);
        _db.SaveChanges();
    }

    public void Delete(string id)
    {
        var existing = _db.Appointments.SingleOrDefault(a => a.Id == id);
        if (existing is null) return;
        _db.Appointments.Remove(existing);
        _db.SaveChanges();
    }

    private static string GenerateId()
    {
        return Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
    }
}
