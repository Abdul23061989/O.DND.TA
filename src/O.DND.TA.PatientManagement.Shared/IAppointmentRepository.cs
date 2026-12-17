using System.Collections.Generic;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public interface IAppointmentRepository
{
    IEnumerable<Appointment> GetAll();
    Appointment? GetById(string id);
    void Add(Appointment appointment);
    void Update(Appointment appointment);
    void Delete(string id);
}
