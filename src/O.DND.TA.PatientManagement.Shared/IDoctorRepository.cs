using System.Collections.Generic;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public interface IDoctorRepository
{
    IEnumerable<Doctor> GetAll();
    Doctor? GetById(string id);
    void Add(Doctor doctor);
    bool Exists(Doctor doctor);
    void Update(Doctor doctor);
    void Delete(string id);
}
