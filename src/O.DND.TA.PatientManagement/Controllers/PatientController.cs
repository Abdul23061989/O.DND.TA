using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public class PatientController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly O.DND.TA.PatientManagement.Shared.IAppointmentRepository _appointmentRepository;
    private readonly ILogger<PatientController> _logger;

    public PatientController(PatientApiClient apiClient, O.DND.TA.PatientManagement.Shared.IAppointmentRepository appointmentRepository, ILogger<PatientController> logger)
    {
        _apiClient = apiClient;
        _appointmentRepository = appointmentRepository;
        _logger = logger;
    }

    public IActionResult Index()
    {
        _logger.LogInformation("[PATIENT] Patient list route redirected to Patients page");
        return RedirectToAction("Index", "Patients");
    }

    [HttpGet]
    public IActionResult Create()
    {
        _logger.LogInformation("[PATIENT] Create patient form accessed");
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(Patient patient)
    {
        patient.FirstName = patient.FirstName?.Trim() ?? string.Empty;
        patient.LastName = patient.LastName?.Trim() ?? string.Empty;
        patient.IdType = patient.IdType?.Trim() ?? string.Empty;
        patient.IdentificationNumber = patient.IdentificationNumber?.Trim() ?? string.Empty;
        patient.Gender = patient.Gender?.Trim() ?? string.Empty;
        patient.CountryCode = patient.CountryCode?.Trim() ?? string.Empty;
        patient.PhoneNumber = patient.PhoneNumber?.Trim() ?? string.Empty;
        patient.ParentGuardianFirstName = patient.ParentGuardianFirstName?.Trim() ?? string.Empty;
        patient.ParentGuardianLastName = patient.ParentGuardianLastName?.Trim() ?? string.Empty;
        patient.RelationshipWithPatient = patient.RelationshipWithPatient?.Trim() ?? string.Empty;

        _logger.LogInformation($"[PATIENT] Creating new patient - FirstName: {patient.FirstName}, LastName: {patient.LastName}, DateOfBirth: {patient.DateOfBirth}, Gender: {patient.Gender}, Phone={patient.CountryCode}{patient.PhoneNumber}");

        if (string.IsNullOrWhiteSpace(patient.FirstName))
        {
            ModelState.AddModelError("FirstName", "First Name is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.LastName))
        {
            ModelState.AddModelError("LastName", "Last Name is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.IdType))
        {
            ModelState.AddModelError("IdType", "ID Type is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.IdentificationNumber))
        {
            ModelState.AddModelError("IdentificationNumber", "ID is required.");
        }
        if (patient.DateOfBirth == default(DateOnly) || patient.DateOfBirth > DateOnly.FromDateTime(DateTime.Now))
        {
            ModelState.AddModelError("DateOfBirth", "Valid Date of Birth is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.Gender))
        {
            ModelState.AddModelError("Gender", "Patient Gender is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.CountryCode))
        {
            ModelState.AddModelError("CountryCode", "Country Code is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.PhoneNumber))
        {
            ModelState.AddModelError("PhoneNumber", "Mobile Number is required.");
        }

        var existingPatients = await _apiClient.GetAllAsync();
        if (existingPatients.Any(p =>
            (p.FirstName.Trim().ToLowerInvariant() == patient.FirstName.Trim().ToLowerInvariant() &&
             p.LastName.Trim().ToLowerInvariant() == patient.LastName.Trim().ToLowerInvariant() &&
             p.DateOfBirth == patient.DateOfBirth &&
             p.Gender.Trim().ToLowerInvariant() == patient.Gender.Trim().ToLowerInvariant()) ||
            (p.IdType.Trim().ToLowerInvariant() == patient.IdType.Trim().ToLowerInvariant() && 
             p.IdentificationNumber.Trim().ToLowerInvariant() == patient.IdentificationNumber.Trim().ToLowerInvariant())))
        {
            ModelState.AddModelError(string.Empty, "A patient with the same details or ID already exists.");
        }

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("[PATIENT] Patient creation failed - Model validation failed");
            return View(patient);
        }

        var createdPatient = await _apiClient.CreateAsync(patient);
        _logger.LogInformation($"[PATIENT] Patient created successfully with ID: {createdPatient.Id}");
        ViewBag.Message = $"Patient submitted successfully. Assigned CUPID: {createdPatient.Id}.";
        ModelState.Clear();
        return View(new Patient());
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        _logger.LogInformation($"[PATIENT] Edit patient form accessed for ID: {id}");
        var model = await _apiClient.GetByIdAsync(id);
        if (model == null)
        {
            _logger.LogWarning($"[PATIENT] Patient not found for ID: {id}");
            return NotFound();
        }
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Patient patient)
    {
        patient.FirstName = patient.FirstName?.Trim() ?? string.Empty;
        patient.LastName = patient.LastName?.Trim() ?? string.Empty;
        patient.IdType = patient.IdType?.Trim() ?? string.Empty;
        patient.IdentificationNumber = patient.IdentificationNumber?.Trim() ?? string.Empty;
        patient.Gender = patient.Gender?.Trim() ?? string.Empty;
        patient.CountryCode = patient.CountryCode?.Trim() ?? string.Empty;
        patient.PhoneNumber = patient.PhoneNumber?.Trim() ?? string.Empty;
        patient.ParentGuardianFirstName = patient.ParentGuardianFirstName?.Trim() ?? string.Empty;
        patient.ParentGuardianLastName = patient.ParentGuardianLastName?.Trim() ?? string.Empty;
        patient.RelationshipWithPatient = patient.RelationshipWithPatient?.Trim() ?? string.Empty;

        _logger.LogInformation($"[PATIENT] Updating patient ID: {patient.Id} - FirstName: {patient.FirstName}, LastName: {patient.LastName}");

        if (string.IsNullOrWhiteSpace(patient.FirstName))
        {
            ModelState.AddModelError("FirstName", "First Name is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.LastName))
        {
            ModelState.AddModelError("LastName", "Last Name is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.IdType))
        {
            ModelState.AddModelError("IdType", "ID Type is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.IdentificationNumber))
        {
            ModelState.AddModelError("IdentificationNumber", "ID is required.");
        }
        if (patient.DateOfBirth == default(DateOnly) || patient.DateOfBirth > DateOnly.FromDateTime(DateTime.Now))
        {
            ModelState.AddModelError("DateOfBirth", "Valid Date of Birth is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.Gender))
        {
            ModelState.AddModelError("Gender", "Patient Gender is required.");
        }

        if (string.IsNullOrWhiteSpace(patient.CountryCode))
        {
            ModelState.AddModelError("CountryCode", "Country Code is required.");
        }
        if (string.IsNullOrWhiteSpace(patient.PhoneNumber))
        {
            ModelState.AddModelError("PhoneNumber", "Mobile Number is required.");
        }

        var existingPatients = await _apiClient.GetAllAsync();
        if (existingPatients.Any(p =>
            p.Id != patient.Id &&
            ((p.FirstName.Trim().ToLowerInvariant() == patient.FirstName.Trim().ToLowerInvariant() &&
              p.LastName.Trim().ToLowerInvariant() == patient.LastName.Trim().ToLowerInvariant() &&
              p.DateOfBirth == patient.DateOfBirth &&
              p.Gender.Trim().ToLowerInvariant() == patient.Gender.Trim().ToLowerInvariant()) ||
             (p.IdType.Trim().ToLowerInvariant() == patient.IdType.Trim().ToLowerInvariant() && 
              p.IdentificationNumber.Trim().ToLowerInvariant() == patient.IdentificationNumber.Trim().ToLowerInvariant()))))
        {
            ModelState.AddModelError(string.Empty, "A patient with the same details or ID already exists.");
        }

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("[PATIENT] Patient update failed - Model validation failed");
            return View(patient);
        }

        await _apiClient.UpdateAsync(patient.Id, patient);
        _logger.LogInformation($"[PATIENT] Patient updated successfully - ID: {patient.Id}");
        TempData["Message"] = "Patient details updated successfully";
        return RedirectToAction(nameof(Index), "Patients");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        _logger.LogInformation($"[PATIENT] Deleting patient ID: {id}");
        var patient = await _apiClient.GetByIdAsync(id);
        if (patient == null)
        {
            _logger.LogWarning($"[PATIENT] Patient not found for deletion ID: {id}");
            TempData["Error"] = $"Patient with ID {id} was not found.";
            return RedirectToAction(nameof(Index), "Patients");
        }

        var appts = _appointmentRepository.GetAll().Where(a => a.PatientId == patient.Id).ToList();
        foreach (var appt in appts)
        {
            appt.Status = "CANCELLED";
            _appointmentRepository.Update(appt);
        }

        await _apiClient.DeleteAsync(id);
        TempData["Message"] = $"Patient {patient.FirstName} {patient.LastName} with id {patient.Id} is deleted successfully";
        return RedirectToAction(nameof(Index), "Patients");
    }
}
