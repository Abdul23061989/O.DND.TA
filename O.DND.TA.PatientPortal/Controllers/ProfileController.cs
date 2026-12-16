using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.PatientPortal.Controllers;

public class ProfileController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly ILogger<ProfileController> _logger;

    public ProfileController(PatientApiClient apiClient, ILogger<ProfileController> logger)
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
            _logger.LogWarning("[PATIENT_PROFILE] Unauthorized access - redirecting to login");
            return RedirectToAction("Index", "Login");
        }

        try
        {
            var patient = await _apiClient.GetByIdAsync(patientId);
            if (patient == null)
            {
                _logger.LogWarning($"[PATIENT_PROFILE] Patient not found: {patientId}");
                return NotFound();
            }

            var profileImageUrl = HttpContext.Session.GetString("ProfileImageUrl") ?? "/images/default-profile.svg";
            ViewBag.ProfileImageUrl = profileImageUrl;
            
            _logger.LogInformation($"[PATIENT_PROFILE] Profile page accessed for patient: {patientId}");
            return View(patient);
        }
        catch (Exception ex)
        {
            _logger.LogError($"[PATIENT_PROFILE] Error loading profile: {ex.Message}");
            return StatusCode(500);
        }
    }

    [HttpGet]
    public IActionResult History()
    {
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrEmpty(patientId))
        {
            return RedirectToAction("Index", "Login");
        }

        _logger.LogInformation($"[PATIENT_PROFILE] History page accessed for patient: {patientId}");
        return View();
    }
}
