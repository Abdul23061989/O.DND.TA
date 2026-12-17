using System.Collections.Generic;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public interface IPatientRepository
{
    IEnumerable<Patient> GetAll();
    Patient? GetById(string id);
    void Add(Patient patient);
    bool Exists(Patient patient);
    void Update(Patient patient);
    void Delete(string id);
}
