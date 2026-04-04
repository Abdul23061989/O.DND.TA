using O.DND.TA.PatientManagement.Models;

namespace O.DND.TA.PatientManagement;

public class PatientRepository
{
    public List<Patient> Patients { get; } = new List<Patient>
    {
        new Patient { Id = 1, Name = "Alice Johnson", Age = 38 },
        new Patient { Id = 2, Name = "Miguel Santos", Age = 54 },
        new Patient { Id = 3, Name = "Sofia Patel", Age = 29 },
        new Patient { Id = 4, Name = "John Doe", Age = 65 },
        new Patient { Id = 5, Name = "Emma Brown", Age = 42 },
    };

    public IEnumerable<Patient> GetAll() => Patients;

    public Patient? GetById(int id) => Patients.SingleOrDefault(p => p.Id == id);

    public void Add(Patient patient)
    {
        patient.Id = Patients.Any() ? Patients.Max(p => p.Id) + 1 : 1;
        Patients.Add(patient);
    }

    public void Update(Patient patient)
    {
        var existing = GetById(patient.Id);
        if (existing is null) return;
        existing.Name = patient.Name;
        existing.Age = patient.Age;
    }
}
