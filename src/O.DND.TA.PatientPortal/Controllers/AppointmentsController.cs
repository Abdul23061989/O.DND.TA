using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientPortal.Controllers;

public class AppointmentsController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly ILogger<AppointmentsController> _logger;

    public AppointmentsController(PatientApiClient apiClient, ILogger<AppointmentsController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrEmpty(patientId))
        {
            _logger.LogWarning("[PATIENT_APPOINTMENTS] Unauthorized access - redirecting to login");
            return RedirectToAction("Index", "Login");
        }

        try
        {
            var appointments = await _apiClient.GetPatientAppointmentsAsync(patientId);
            _logger.LogInformation("[PATIENT_APPOINTMENTS] Appointments page loaded. Found {AppointmentCount} appointments.", appointments.Count);
            return View(appointments);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PATIENT_APPOINTMENTS] Error loading appointments");
            ViewBag.Error = "Appointments could not be loaded. Please try again later.";
            return View(new List<Appointment>());
        }
    }
}