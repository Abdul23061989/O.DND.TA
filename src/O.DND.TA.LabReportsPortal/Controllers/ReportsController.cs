using System.Net;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.LabReportsPortal.Controllers;

public sealed class ReportsController(
    LabReportsApiClient reportsApiClient,
    ILogger<ReportsController> logger) : Controller
{
    private const long MaximumFileSizeBytes = 100L * 1024 * 1024;
    private const string LabTechnicianRole = "LAB_TECHNICIAN";

    [HttpGet]
    public IActionResult Index()
    {
        if (!IsLabTechnicianSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        ViewBag.LabTechID = HttpContext.Session.GetString("LabTechID");
        ViewBag.LabTechName = HttpContext.Session.GetString("LabTechName");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaximumFileSizeBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximumFileSizeBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(
        string patientId,
        string title,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (!IsLabTechnicianSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        ViewBag.LabTechID = HttpContext.Session.GetString("LabTechID");
        ViewBag.LabTechName = HttpContext.Session.GetString("LabTechName");
        if (string.IsNullOrWhiteSpace(patientId) ||
            string.IsNullOrWhiteSpace(title) ||
            file is null ||
            file.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Enter the patient CUPID and report title, then choose a file.");
            return View("Index");
        }

        if (file.Length > MaximumFileSizeBytes)
        {
            ModelState.AddModelError(string.Empty, "Files must be 100 MB or smaller.");
            return View("Index");
        }

        var sessionToken = HttpContext.Session.GetString("LabTechSessionToken");
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return RedirectToAction("Index", "Login");
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var report = await reportsApiClient.UploadAsync(
                patientId.Trim(),
                title.Trim(),
                file.FileName,
                stream,
                sessionToken,
                cancellationToken);
            TempData["Message"] = $"“{report.Title}” uploaded for patient {report.PatientId}.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(
                exception,
                "Lab report upload failed for patient {PatientId} by Lab Technician {LabTechnicianId}.",
                patientId,
                HttpContext.Session.GetString("LabTechID"));
            if (exception.StatusCode == HttpStatusCode.Unauthorized)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Index", "Login");
            }

            ModelState.AddModelError(string.Empty, exception.StatusCode switch
            {
                HttpStatusCode.BadRequest => "Unsupported file type or size. See the accepted formats below.",
                HttpStatusCode.NotFound => "Patient CUPID was not found.",
                _ => "The report could not be uploaded. Please try again."
            });
            return View("Index");
        }
    }

    private bool IsLabTechnicianSignedIn() =>
        !string.IsNullOrWhiteSpace(HttpContext.Session.GetString("LabTechSessionToken")) &&
        string.Equals(
            HttpContext.Session.GetString("LabTechRole"),
            LabTechnicianRole,
            StringComparison.Ordinal);
}
