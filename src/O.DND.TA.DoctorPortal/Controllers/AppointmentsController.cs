using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.DoctorPortal.Controllers;

public class AppointmentsController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly DoctorApiClient _doctorApiClient;
    private readonly ILogger<AppointmentsController> _logger;

    public AppointmentsController(
        PatientApiClient apiClient,
        DoctorApiClient doctorApiClient,
        ILogger<AppointmentsController> logger)
    {
        _apiClient = apiClient;
        _doctorApiClient = doctorApiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? view = null)
    {
        var doctorId = HttpContext.Session.GetString("DoctorId");
        var sessionToken = HttpContext.Session.GetString("DoctorSessionToken");
        if (string.IsNullOrWhiteSpace(doctorId) || string.IsNullOrWhiteSpace(sessionToken))
        {
            return RedirectToAction("Index", "Login");
        }

        var selectedView = string.Equals(view, "history", StringComparison.OrdinalIgnoreCase)
            ? "history"
            : "upcoming";

        try
        {
            var appointments = await _apiClient.GetDoctorAppointmentsAsync(doctorId, sessionToken);
            var now = DateTime.Now;
            var activeAppointments = appointments.Where(a =>
                !string.Equals(a.Status, "DELETED", StringComparison.OrdinalIgnoreCase));

            var visibleAppointments = selectedView == "history"
                ? activeAppointments
                    .Where(a => a.AppointmentDateTime < now)
                    .OrderByDescending(a => a.AppointmentDateTime)
                    .ToList()
                : activeAppointments
                    .Where(a => a.AppointmentDateTime >= now &&
                        !string.Equals(a.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(a => a.AppointmentDateTime)
                    .ToList();

            ViewBag.SelectedView = selectedView;
            ViewBag.DoctorName = HttpContext.Session.GetString("DoctorName");
            return View(visibleAppointments);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[DOCTOR_APPOINTMENTS] Failed to load appointments for doctor {DoctorId}", doctorId);
            ViewBag.Error = "Appointments could not be loaded. Please try again later.";
            ViewBag.SelectedView = selectedView;
            ViewBag.DoctorName = HttpContext.Session.GetString("DoctorName");
            return View(new List<O.DND.TA.PatientManagement.Shared.Models.Appointment>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> PatientDetails(string patientId)
    {
        var doctorId = HttpContext.Session.GetString("DoctorId");
        var sessionToken = HttpContext.Session.GetString("DoctorSessionToken");
        if (string.IsNullOrWhiteSpace(doctorId) || string.IsNullOrWhiteSpace(sessionToken))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(patientId))
        {
            return BadRequest();
        }

        try
        {
            var details = await _doctorApiClient.GetPatientDetailsAsync(doctorId, patientId, sessionToken);
            return details is null ? NotFound() : Json(details);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            HttpContext.Session.Clear();
            return Unauthorized();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[DOCTOR_APPOINTMENTS] Failed to load patient details for doctor {DoctorId}", doctorId);
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }
}
