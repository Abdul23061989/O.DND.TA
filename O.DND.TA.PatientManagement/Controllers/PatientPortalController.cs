using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.PatientManagement.Controllers;

public class PatientPortalController : Controller
{
    private readonly O.DND.TA.PatientManagement.Shared.IPatientRepository _patientRepository;
    private readonly ILogger<PatientPortalController> _logger;

    public PatientPortalController(O.DND.TA.PatientManagement.Shared.IPatientRepository patientRepository, ILogger<PatientPortalController> logger)
    {
        _patientRepository = patientRepository;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        _logger.LogInformation("[PATIENT PORTAL] Patient Portal page accessed");
        var patientUser = HttpContext.Session.GetString("PatientUser");
        if (!string.IsNullOrEmpty(patientUser))
        {
            return RedirectToAction("Dashboard");
        }
        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult Login()
    {
        _logger.LogInformation("[PATIENT PORTAL] Patient login page accessed");
        var patientUser = HttpContext.Session.GetString("PatientUser");
        if (!string.IsNullOrEmpty(patientUser))
        {
            return RedirectToAction("Dashboard");
        }
        return View();
    }

    [HttpPost]
    public IActionResult Login(string cupid, string mobileNumber)
    {
        _logger.LogInformation($"[PATIENT PORTAL] Patient login attempt with CUPID: {cupid}");
        
        if (string.IsNullOrWhiteSpace(cupid) || string.IsNullOrWhiteSpace(mobileNumber))
        {
            ViewBag.Error = "CUPID and Mobile Number are required.";
            return View();
        }

        // In a real scenario, mobile number would be stored in the Patient model
        // For now, we'll accept any non-empty mobile number
        var patient = _patientRepository.GetById(cupid);
        
        if (patient == null)
        {
            _logger.LogWarning($"[PATIENT PORTAL] Failed login attempt - Patient not found with CUPID: {cupid}");
            ViewBag.Error = "Invalid CUPID or Mobile Number.";
            return View();
        }

        _logger.LogInformation($"[PATIENT PORTAL] Patient {cupid} logged in successfully");
        HttpContext.Session.SetString("PatientUser", patient.Id);
        HttpContext.Session.SetString("PatientName", $"{patient.FirstName} {patient.LastName}");
        return RedirectToAction("Dashboard");
    }

    [HttpGet]
    public IActionResult Dashboard()
    {
        _logger.LogInformation("[PATIENT PORTAL] Patient Dashboard accessed");
        var patientUser = HttpContext.Session.GetString("PatientUser");
        if (string.IsNullOrEmpty(patientUser))
        {
            return RedirectToAction("Login");
        }

        var patient = _patientRepository.GetById(patientUser);
        if (patient == null)
        {
            HttpContext.Session.Remove("PatientUser");
            return RedirectToAction("Login");
        }

        return View(patient);
    }

    [HttpGet]
    public IActionResult Logout()
    {
        var patientUser = HttpContext.Session.GetString("PatientUser");
        _logger.LogInformation($"[PATIENT PORTAL] Patient {patientUser} logged out");
        HttpContext.Session.Remove("PatientUser");
        HttpContext.Session.Remove("PatientName");
        return RedirectToAction("Login");
    }
}
