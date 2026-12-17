using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public interface ILabReportRepository
{
    Task<IReadOnlyList<LabReport>> GetByPatientIdAsync(
        string patientId,
        CancellationToken cancellationToken);

    Task<LabReport?> GetByIdAsync(string reportId, CancellationToken cancellationToken);

    Task AddAsync(LabReport report, Stream content, CancellationToken cancellationToken);

    Task<Stream?> OpenContentAsync(string reportId, CancellationToken cancellationToken);
}
