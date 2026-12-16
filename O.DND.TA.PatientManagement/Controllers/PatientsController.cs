using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public class PatientsController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly ILogger<PatientsController> _logger;

    public PatientsController(PatientApiClient apiClient, ILogger<PatientsController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        _logger.LogInformation("[PATIENTS] Patients page accessed");
        var patients = await _apiClient.GetAllAsync();
        return View(patients);
    }

    [HttpGet]
    public IActionResult AddPatient()
    {
        _logger.LogInformation("[PATIENTS] Add patient form accessed");
        return View(new Patient());
    }

    [HttpPost]
    public async Task<IActionResult> AddPatient(O.DND.TA.PatientManagement.Shared.Models.Patient patient, string? CountryCode, string? Landmark, 
        string? EmergencyContactFirstName, string? EmergencyContactLastName, string? RelationshipWithPatient,
        string? SelectedEmergencyContactId, string? contactType)
    {
        _logger.LogInformation("[PATIENTS] Adding new patient");

        if (string.IsNullOrWhiteSpace(patient.PhoneNumber))
        {
            ModelState.AddModelError("PhoneNumber", "The Mobile Number field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }

        // Validate required fields
        if (string.IsNullOrWhiteSpace(patient.FirstName))
        {
            ModelState.AddModelError("FirstName", "The FirstName field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }
        if (string.IsNullOrWhiteSpace(patient.LastName))
        {
            ModelState.AddModelError("LastName", "The LastName field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }
        if (string.IsNullOrWhiteSpace(patient.Email))
        {
            ModelState.AddModelError("Email", "The Email field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }
        if (string.IsNullOrWhiteSpace(patient.StreetAddress))
        {
            ModelState.AddModelError("StreetAddress", "The StreetAddress field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }
        if (string.IsNullOrWhiteSpace(patient.City))
        {
            ModelState.AddModelError("City", "The City field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }
        if (string.IsNullOrWhiteSpace(patient.State))
        {
            ModelState.AddModelError("State", "The State field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }
        if (string.IsNullOrWhiteSpace(patient.PostalCode))
        {
            ModelState.AddModelError("PostalCode", "The PostalCode field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }
        if (string.IsNullOrWhiteSpace(patient.Country))
        {
            ModelState.AddModelError("Country", "The Country field is required.");
            TempData["Error"] = "Please fill in all mandatory fields marked with *.";
            return View(patient);
        }
        patient.CountryCode = CountryCode?.Trim() ?? string.Empty;
        patient.PhoneNumber = patient.PhoneNumber?.Trim() ?? string.Empty;

        try
        {
            // Store landmark if provided
            patient.Landmark = Landmark ?? string.Empty;
            
            // Add patient via API
            await _apiClient.CreateAsync(patient);
            _logger.LogInformation($"[PATIENTS] Patient added successfully with ID: {patient.Id}");
            TempData["Message"] = $"Patient added successfully. CUPID: {patient.Id}";
            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            _logger.LogError($"[PATIENTS] Error adding patient: {ex.Message}");
            TempData["Error"] = "Error adding patient. Please try again later.";
            return View(patient);
        }
    }

    public async Task<IActionResult> Export()
    {
        _logger.LogInformation("[PATIENTS] Export patients requested");
        var patients = await _apiClient.GetAllAsync();
        var csv = "CUPID,First Name,Last Name,Date of Birth,Age,Gender,ID Type,Identification Number,Country Code,Mobile Number\n";
        foreach (var p in patients)
        {
            csv += $"{p.Id},{p.FirstName},{p.LastName},{p.DateOfBirth:yyyy-MM-dd},{p.Age},{p.Gender},{p.IdType},{p.IdentificationNumber},{p.CountryCode},{p.PhoneNumber}\n";
        }
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "patients.csv");
    }
}
