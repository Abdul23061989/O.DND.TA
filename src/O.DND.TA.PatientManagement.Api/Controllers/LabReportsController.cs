using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using O.DND.TA.PatientManagement.Api.Services;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("api/lab-reports")]
public sealed class LabReportsController(
    ILabReportService reports,
    ClinicalStaffSessionService sessions,
    IConfiguration configuration,
    ILogger<LabReportsController> logger) : ControllerBase
{
    private const long MaximumFileSizeBytes = 100L * 1024 * 1024;

    /// <summary>Uploads a PDF, scan, or structured lab report for a patient.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaximumFileSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximumFileSizeBytes)]
    [ProducesResponseType(typeof(LabReportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Upload(
        [FromForm] UploadLabReportForm request,
        [FromHeader(Name = "X-Vitals-Session")] string? sessionToken,
        CancellationToken cancellationToken)
    {
        var session = GetLabTechnicianSession(sessionToken);
        if (session is null)
        {
            return Unauthorized();
        }

        LabReportResponse report;
        await using (var content = request.File.OpenReadStream())
        {
            try
            {
                report = await reports.UploadAsync(
                    request.PatientId,
                    request.Title,
                    request.File.FileName,
                    request.File.Length,
                    content,
                    session,
                    cancellationToken);
            }
            catch (ArgumentException exception)
            {
                return BadRequest(new { message = exception.Message });
            }
            catch (KeyNotFoundException exception)
            {
                return NotFound(new { message = exception.Message });
            }
        }

        logger.LogInformation(
            "Lab report {ReportId} uploaded for patient {PatientId} by Lab Technician {LabTechnicianId}.",
            report.ReportId,
            report.PatientId,
            report.LabTechnicianId);

        return CreatedAtAction(
            nameof(GetPatientFile),
            new { patientId = report.PatientId, reportId = report.ReportId },
            report);
    }

    /// <summary>Lists reports belonging to one authenticated Patient Portal account.</summary>
    [HttpGet("patients/{patientId}")]
    [ProducesResponseType(typeof(IReadOnlyList<LabReportResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientReports(
        string patientId,
        [FromHeader(Name = "X-Patient-Portal-Key")] string? portalKey,
        CancellationToken cancellationToken)
    {
        if (!IsValidPatientPortalKey(portalKey))
        {
            return Unauthorized();
        }

        try
        {
            var patientReports = await reports.GetPatientReportsAsync(patientId, cancellationToken);
            return Ok(patientReports);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    /// <summary>Streams one report only when it belongs to the authenticated patient.</summary>
    [HttpGet("patients/{patientId}/{reportId}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientFile(
        string patientId,
        string reportId,
        [FromHeader(Name = "X-Patient-Portal-Key")] string? portalKey,
        CancellationToken cancellationToken)
    {
        if (!IsValidPatientPortalKey(portalKey))
        {
            return Unauthorized();
        }

        var download = await reports.OpenPatientFileAsync(patientId, reportId, cancellationToken);
        if (download is null)
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(download.Content, "application/octet-stream", download.Report.FileName, enableRangeProcessing: true);
    }

    private ClinicalStaffSession? GetLabTechnicianSession(string? sessionToken)
    {
        var session = sessions.Find(sessionToken);
        return session?.Role == "LAB_TECHNICIAN" ? session : null;
    }

    private bool IsValidPatientPortalKey(string? suppliedKey)
    {
        var configuredKey = configuration["PatientPortalReportsKey"];
        if (string.IsNullOrEmpty(configuredKey) || string.IsNullOrEmpty(suppliedKey))
        {
            return false;
        }

        var configuredBytes = Encoding.UTF8.GetBytes(configuredKey);
        var suppliedBytes = Encoding.UTF8.GetBytes(suppliedKey);
        return configuredBytes.Length == suppliedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(configuredBytes, suppliedBytes);
    }

    /// <summary>Form data for an uploaded laboratory report or scan.</summary>
    public sealed record UploadLabReportForm
    {
        [Required, MaxLength(450)]
        public required string PatientId { get; init; }

        [Required, MaxLength(200)]
        public required string Title { get; init; }

        [Required]
        [BindRequired]
        public required IFormFile File { get; init; }
    }
}
