using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Api.Services;

public sealed class LabReportService(
    ILabReportRepository reports,
    IPatientRepository patients,
    ILogger<LabReportService> logger) : ILabReportService
{
    private const long MaximumFileSizeBytes = 100L * 1024 * 1024;
    private static readonly IReadOnlyDictionary<string, string> SupportedFormats =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "PDF",
            [".dcm"] = "DICOM",
            [".dicom"] = "DICOM",
            [".jpg"] = "JPEG",
            [".jpeg"] = "JPEG",
            [".png"] = "PNG",
            [".tif"] = "TIFF",
            [".tiff"] = "TIFF",
            [".csv"] = "CSV",
            [".json"] = "FHIR / JSON",
            [".xml"] = "FHIR XML / CDA",
            [".hl7"] = "HL7 v2",
            [".txt"] = "HL7 / text",
            [".nii"] = "NIfTI",
            [".nrrd"] = "NRRD",
            [".mha"] = "MetaImage",
            [".mhd"] = "MetaImage",
            [".zip"] = "Medical imaging archive"
        };

    public async Task<LabReportResponse> UploadAsync(
        string patientId,
        string title,
        string fileName,
        long fileSizeBytes,
        Stream content,
        ClinicalStaffSession uploadedBy,
        CancellationToken cancellationToken)
    {
        var cleanFileName = Path.GetFileName(fileName.Replace('\\', '/')).Trim();
        var format = GetFormat(cleanFileName);
        if (format is null)
        {
            throw new ArgumentException(
                "Unsupported format. Use PDF, common image formats, DICOM, NIfTI/NRRD/MetaImage, FHIR/HL7, CSV, or ZIP.",
                nameof(fileName));
        }

        if (fileSizeBytes <= 0 || fileSizeBytes > MaximumFileSizeBytes)
        {
            throw new ArgumentException("Choose a non-empty file no larger than 100 MB.", nameof(fileSizeBytes));
        }

        var patient = patients.GetById(patientId.Trim());
        if (patient is null)
        {
            throw new KeyNotFoundException("Patient ID was not found.");
        }

        var report = new LabReport
        {
            ReportId = $"rep_{Guid.NewGuid():N}",
            PatientId = patient.Id,
            LabTechnicianId = uploadedBy.StaffId,
            LabTechnicianName = uploadedBy.StaffName,
            Title = title.Trim(),
            FileName = cleanFileName,
            Format = format,
            FileSizeBytes = fileSizeBytes,
            UploadedAt = DateTimeOffset.UtcNow
        };

        await reports.AddAsync(report, content, cancellationToken);
        return ToResponse(report);
    }

    public async Task<IReadOnlyList<LabReportResponse>> GetPatientReportsAsync(
        string patientId,
        CancellationToken cancellationToken)
    {
        if (patients.GetById(patientId) is null)
        {
            throw new KeyNotFoundException("Patient was not found.");
        }

        var patientReports = await reports.GetByPatientIdAsync(patientId, cancellationToken);
        return patientReports.Select(ToResponse).ToList();
    }

    public async Task<LabReportDownload?> OpenPatientFileAsync(
        string patientId,
        string reportId,
        CancellationToken cancellationToken)
    {
        var report = await reports.GetByIdAsync(reportId, cancellationToken);
        if (report is null || !string.Equals(report.PatientId, patientId, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var content = await reports.OpenContentAsync(reportId, cancellationToken);
        if (content is null)
        {
            logger.LogError("Lab report file {ReportId} is missing from storage.", reportId);
            return null;
        }

        return new LabReportDownload(ToResponse(report), content);
    }

    private static string? GetFormat(string fileName)
    {
        if (fileName.EndsWith(".nii.gz", StringComparison.OrdinalIgnoreCase))
        {
            return "NIfTI (compressed)";
        }

        var extension = Path.GetExtension(fileName);
        return SupportedFormats.TryGetValue(extension, out var format) ? format : null;
    }

    private static LabReportResponse ToResponse(LabReport report) => new(
        report.ReportId,
        report.PatientId,
        report.LabTechnicianId,
        report.LabTechnicianName,
        report.Title,
        report.FileName,
        report.Format,
        report.FileSizeBytes,
        report.UploadedAt);
}
