using System.Net;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.VitalsPortal.Models;

namespace O.DND.TA.VitalsPortal.Controllers;

public sealed class VitalsController(
    PatientVitalsApiClient vitalsApiClient,
    ILogger<VitalsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? patientId, CancellationToken cancellationToken)
    {
        if (!IsSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        try
        {
            var patients = await vitalsApiClient.GetPatientsAsync(cancellationToken);
            var selectedId = patientId ?? patients.FirstOrDefault()?.Id;
            var appointments = await vitalsApiClient.GetAppointmentsAsync(cancellationToken);
            List<PatientVitalResponse> records = string.IsNullOrWhiteSpace(selectedId)
                ? []
                : (await vitalsApiClient.GetPatientVitalsAsync(
                        selectedId,
                        HttpContext.Session.GetString("VitalsSessionToken")!,
                        cancellationToken))
                    .OrderByDescending(vital => vital.RecordedAt)
                    .ToList();
            return View(new VitalsIndexViewModel(patients, appointments, records, selectedId, null));
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Unable to load the Vitals Portal.");
            return View(new VitalsIndexViewModel(
                [],
                [],
                [],
                patientId,
                "Unable to load patient or vital history. Please retry."));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Record(VitalEntryForm form, CancellationToken cancellationToken)
    {
        if (!IsSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        if (form.SystolicBp.HasValue != form.DiastolicBp.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Enter both systolic and diastolic blood pressure, or leave both blank.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Review the measurement values and try again.";
            return RedirectToAction(nameof(Index), new { patientId = form.PatientId });
        }

        try
        {
            await vitalsApiClient.CreateAsync(
                new CreatePatientVitalRequest
                {
                    PatientId = form.PatientId,
                    AppointmentId = form.AppointmentId,
                    Measurements = form.ToMeasurements(),
                    Notes = form.Notes
                },
                HttpContext.Session.GetString("VitalsSessionToken")!,
                cancellationToken);
            TempData["Message"] = "Vitals were recorded as a new timestamped entry.";
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to record patient vitals.");
            TempData["Error"] = exception.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Your Vitals Portal session expired. Sign in again.",
                HttpStatusCode.NotFound => "The selected patient was not found.",
                _ => "Unable to record these vitals. Confirm the appointment and measurements."
            };
            if (exception.StatusCode == HttpStatusCode.Unauthorized)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Index", "Login");
            }
        }

        return RedirectToAction(nameof(Index), new { patientId = form.PatientId });
    }

    [HttpGet]
    public async Task<IActionResult> Correct(
        string vitalId,
        CancellationToken cancellationToken)
    {
        if (!IsSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        try
        {
            var original = await vitalsApiClient.GetByIdAsync(
                vitalId,
                HttpContext.Session.GetString("VitalsSessionToken")!,
                cancellationToken);
            if (!original.IsVoided)
            {
                ViewBag.Original = original;
                return View(VitalCorrectionForm.From(original));
            }

            return NotFound();
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to load vital entry for correction.");
            return exception.StatusCode == HttpStatusCode.NotFound
                ? NotFound()
                : StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Correct(
        string vitalId,
        string patientId,
        VitalCorrectionForm form,
        CancellationToken cancellationToken)
    {
        if (!IsSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        if (form.SystolicBp.HasValue != form.DiastolicBp.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Enter both systolic and diastolic blood pressure, or leave both blank.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Review the corrected values and try again.";
            return RedirectToAction(nameof(Index), new { patientId });
        }

        try
        {
            await vitalsApiClient.CorrectAsync(
                vitalId,
                new CorrectPatientVitalRequest
                {
                    Reason = form.Reason,
                    Measurements = form.ToMeasurements(),
                    Notes = form.Notes
                },
                HttpContext.Session.GetString("VitalsSessionToken")!,
                cancellationToken);
            TempData["Message"] = "The original was voided and a corrected entry was appended.";
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to correct vital entry {VitalId}.", vitalId);
            TempData["Error"] = exception.StatusCode == HttpStatusCode.Conflict
                ? "This entry has already been corrected."
                : "Unable to correct this entry. Please retry.";
        }

        return RedirectToAction(nameof(Index), new { patientId });
    }

    private bool IsSignedIn() =>
        !string.IsNullOrWhiteSpace(HttpContext.Session.GetString("VitalsSessionToken")) &&
        !string.IsNullOrWhiteSpace(HttpContext.Session.GetString("VitalsStaffId"));
}
