namespace O.DND.TA.PatientManagement.Shared.Models;

public sealed class LabReport
{
    public string ReportId { get; set; } = string.Empty;
    public string PatientId { get; set; } = string.Empty;
    public string LabTechnicianId { get; set; } = string.Empty;
    public string LabTechnicianName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTimeOffset UploadedAt { get; set; }
}

/// <summary>Report metadata returned to authorized portal users.</summary>
public sealed record LabReportResponse(
    string ReportId,
    string PatientId,
    string LabTechnicianId,
    string LabTechnicianName,
    string Title,
    string FileName,
    string Format,
    long FileSizeBytes,
    DateTimeOffset UploadedAt);
