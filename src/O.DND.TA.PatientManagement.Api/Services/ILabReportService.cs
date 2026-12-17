using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Api.Services;

public interface ILabReportService
{
    Task<LabReportResponse> UploadAsync(
        string patientId,
        string title,
        string fileName,
        long fileSizeBytes,
        Stream content,
        ClinicalStaffSession uploadedBy,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<LabReportResponse>> GetPatientReportsAsync(
        string patientId,
        CancellationToken cancellationToken);

    Task<LabReportDownload?> OpenPatientFileAsync(
        string patientId,
        string reportId,
        CancellationToken cancellationToken);
}

public sealed record LabReportDownload(LabReportResponse Report, Stream Content);
