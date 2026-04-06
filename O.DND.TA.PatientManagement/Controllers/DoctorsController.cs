using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public class DoctorsController : Controller
{
    private readonly DoctorApiClient _apiClient;
    private readonly ILogger<DoctorsController> _logger;

    public DoctorsController(DoctorApiClient apiClient, ILogger<DoctorsController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        _logger.LogInformation("[DOCTORS] Doctors page accessed");
        var doctors = await _apiClient.GetAllAsync();
        return View(doctors);
    }

    [HttpGet]
    public IActionResult Create()
    {
        _logger.LogInformation("[DOCTORS] Create doctor form accessed");
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(Doctor doctor)
    {
        doctor.FirstName = doctor.FirstName?.Trim() ?? string.Empty;
        doctor.LastName = doctor.LastName?.Trim() ?? string.Empty;
        doctor.IdType = doctor.IdType?.Trim() ?? string.Empty;
        doctor.IdentificationNumber = doctor.IdentificationNumber?.Trim() ?? string.Empty;
        doctor.Gender = doctor.Gender?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(doctor.FirstName))
            ModelState.AddModelError("FirstName", "First Name is required.");
        if (string.IsNullOrWhiteSpace(doctor.LastName))
            ModelState.AddModelError("LastName", "Last Name is required.");
        if (string.IsNullOrWhiteSpace(doctor.IdType))
            ModelState.AddModelError("IdType", "ID Type is required.");
        if (string.IsNullOrWhiteSpace(doctor.IdentificationNumber))
            ModelState.AddModelError("IdentificationNumber", "ID Number is required.");
        if (doctor.DateOfBirth == default(DateOnly) || doctor.DateOfBirth > DateOnly.FromDateTime(DateTime.Now))
            ModelState.AddModelError("DateOfBirth", "Valid Date of Birth is required.");
        if (string.IsNullOrWhiteSpace(doctor.Gender))
            ModelState.AddModelError("Gender", "Gender is required.");

        var existingDoctors = await _apiClient.GetAllAsync();
        if (existingDoctors.Any(d =>
            (d.FirstName.Trim().ToLowerInvariant() == doctor.FirstName.ToLowerInvariant() &&
             d.LastName.Trim().ToLowerInvariant() == doctor.LastName.ToLowerInvariant() &&
             d.DateOfBirth == doctor.DateOfBirth &&
             d.Gender.Trim().ToLowerInvariant() == doctor.Gender.ToLowerInvariant()) ||
            (d.IdType.Trim().ToLowerInvariant() == doctor.IdType.ToLowerInvariant() &&
             d.IdentificationNumber.Trim().ToLowerInvariant() == doctor.IdentificationNumber.ToLowerInvariant())))
        {
            ModelState.AddModelError(string.Empty, "A doctor with the same details or ID already exists.");
        }

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("[DOCTORS] Doctor creation failed — validation errors");
            return View(doctor);
        }

        var created = await _apiClient.CreateAsync(doctor);
        _logger.LogInformation($"[DOCTORS] Doctor created with ID: {created.Id}");
        ViewBag.Message = $"Doctor submitted successfully. Assigned ID: {created.Id}.";
        ModelState.Clear();
        return View(new Doctor());
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        _logger.LogInformation($"[DOCTORS] Edit doctor form accessed for ID: {id}");
        var doctor = await _apiClient.GetByIdAsync(id);
        if (doctor == null) return NotFound();
        return View(doctor);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Doctor doctor)
    {
        doctor.FirstName = doctor.FirstName?.Trim() ?? string.Empty;
        doctor.LastName = doctor.LastName?.Trim() ?? string.Empty;
        doctor.IdType = doctor.IdType?.Trim() ?? string.Empty;
        doctor.IdentificationNumber = doctor.IdentificationNumber?.Trim() ?? string.Empty;
        doctor.Gender = doctor.Gender?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(doctor.FirstName))
            ModelState.AddModelError("FirstName", "First Name is required.");
        if (string.IsNullOrWhiteSpace(doctor.LastName))
            ModelState.AddModelError("LastName", "Last Name is required.");
        if (string.IsNullOrWhiteSpace(doctor.IdType))
            ModelState.AddModelError("IdType", "ID Type is required.");
        if (string.IsNullOrWhiteSpace(doctor.IdentificationNumber))
            ModelState.AddModelError("IdentificationNumber", "ID Number is required.");
        if (doctor.DateOfBirth == default(DateOnly) || doctor.DateOfBirth > DateOnly.FromDateTime(DateTime.Now))
            ModelState.AddModelError("DateOfBirth", "Valid Date of Birth is required.");
        if (string.IsNullOrWhiteSpace(doctor.Gender))
            ModelState.AddModelError("Gender", "Gender is required.");

        if (!ModelState.IsValid) return View(doctor);

        await _apiClient.UpdateAsync(doctor.Id, doctor);
        _logger.LogInformation($"[DOCTORS] Doctor updated — ID: {doctor.Id}");
        TempData["Message"] = $"Doctor {doctor.FirstName} {doctor.LastName} updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        _logger.LogInformation($"[DOCTORS] Deleting doctor ID: {id}");
        var doctor = await _apiClient.GetByIdAsync(id);
        if (doctor == null)
        {
            TempData["Error"] = $"Doctor with ID {id} was not found.";
            return RedirectToAction(nameof(Index));
        }
        await _apiClient.DeleteAsync(id);
        TempData["Message"] = $"Doctor {doctor.FirstName} {doctor.LastName} with id {doctor.Id} is deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Export()
    {
        var doctors = await _apiClient.GetAllAsync();
        var csv = "Doctor ID,First Name,Last Name,Date of Birth,Gender,ID Type,Identification Number\n";
        foreach (var d in doctors)
            csv += $"{d.Id},{d.FirstName},{d.LastName},{d.DateOfBirth:yyyy-MM-dd},{d.Gender},{d.IdType},{d.IdentificationNumber}\n";
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "doctors.csv");
    }
}
