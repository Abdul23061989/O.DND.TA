using System.Net;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientPortal.Models;

namespace O.DND.TA.PatientPortal.Controllers;

public sealed class ReportsController(
    LabReportsApiClient reportsApiClient,
    IConfiguration configuration,
    ILogger<ReportsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrWhiteSpace(patientId))
        {
            return RedirectToAction("Index", "Login");
        }

        var portalKey = configuration["PatientPortalReportsKey"];
        if (string.IsNullOrWhiteSpace(portalKey))
        {
            logger.LogError("Patient Portal report access is not configured.");
            return View(new PatientReportsViewModel([], "Reports & Scans are temporarily unavailable."));
        }

        try
        {
            var reports = await reportsApiClient.GetPatientReportsAsync(
                patientId,
                portalKey,
                cancellationToken);
            return View(new PatientReportsViewModel(reports, null));
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Unable to load reports for patient {PatientId}.", patientId);
            return View(new PatientReportsViewModel([], "Reports could not be loaded. Please try again later."));
        }
    }

    [HttpGet("/Reports/Download/{reportId}")]
    public async Task<IActionResult> Download(string reportId, CancellationToken cancellationToken)
    {
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrWhiteSpace(patientId))
        {
            return RedirectToAction("Index", "Login");
        }

        var portalKey = configuration["PatientPortalReportsKey"];
        if (string.IsNullOrWhiteSpace(portalKey))
        {
            logger.LogError("Patient Portal report access is not configured.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        using var response = await reportsApiClient.DownloadAsync(
            patientId,
            reportId,
            portalKey,
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError(
                "Unable to download report {ReportId} for patient {PatientId}; API returned {StatusCode}.",
                reportId,
                patientId,
                response.StatusCode);
            return StatusCode((int)response.StatusCode);
        }

        Response.ContentType = "application/octet-stream";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (response.Content.Headers.ContentLength is long contentLength)
        {
            Response.ContentLength = contentLength;
        }

        if (response.Content.Headers.ContentDisposition is not null)
        {
            Response.Headers.ContentDisposition = response.Content.Headers.ContentDisposition.ToString();
        }

        await response.Content.CopyToAsync(Response.Body, cancellationToken);
        return new EmptyResult();
    }
}
