using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public interface IPatientVitalRepository
{
    Task<IReadOnlyList<PatientVital>> GetByPatientIdAsync(string patientId, CancellationToken cancellationToken);
    Task<PatientVital?> GetByIdAsync(string vitalId, CancellationToken cancellationToken);
    Task AddAsync(PatientVital vital, CancellationToken cancellationToken);
    Task AddCorrectionAsync(
        PatientVital original,
        PatientVital correction,
        string staffId,
        string reason,
        CancellationToken cancellationToken);
}
