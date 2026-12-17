using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public class DoctorsController : Controller
{
    private readonly O.DND.TA.PatientManagement.Shared.IDoctorRepository _repository;
    private readonly ILogger<DoctorsController> _logger;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public DoctorsController(O.DND.TA.PatientManagement.Shared.IDoctorRepository repository, ILogger<DoctorsController> logger, IWebHostEnvironment webHostEnvironment)
    {
        _repository = repository;
        _logger = logger;
        _webHostEnvironment = webHostEnvironment;
    }

    public IActionResult Index()
    {
        _logger.LogInformation("[DOCTORS] Doctors page accessed");
        try
        {
            var doctors = _repository.GetAll().ToList();
            return View(doctors);
        }
        catch (Exception ex)
        {
            _logger.LogError($"[DOCTORS] Error fetching doctors list: {ex.Message}");
            TempData["Error"] = $"Unable to load doctors list. Please try again later.";
            return View(new List<Doctor>());
        }
    }

    [HttpGet]
    public IActionResult Create()
    {
        _logger.LogInformation("[DOCTORS] Create doctor form accessed");
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(Doctor doctor, IFormFile? profileImageFile)
    {
        doctor.FirstName = doctor.FirstName?.Trim() ?? string.Empty;
        doctor.LastName = doctor.LastName?.Trim() ?? string.Empty;
        doctor.IdType = doctor.IdType?.Trim() ?? string.Empty;
        doctor.IdentificationNumber = doctor.IdentificationNumber?.Trim() ?? string.Empty;
        doctor.CountryCode = doctor.CountryCode?.Trim() ?? string.Empty;
        doctor.PhoneNumber = doctor.PhoneNumber?.Trim() ?? string.Empty;
        doctor.Gender = doctor.Gender?.Trim() ?? string.Empty;
        doctor.DoctorType = doctor.DoctorType?.Trim() ?? string.Empty;
        doctor.LicenseNumber = doctor.LicenseNumber?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(doctor.FirstName))
            ModelState.AddModelError("FirstName", "First Name is required.");
        if (string.IsNullOrWhiteSpace(doctor.LastName))
            ModelState.AddModelError("LastName", "Last Name is required.");
        if (string.IsNullOrWhiteSpace(doctor.IdType))
            ModelState.AddModelError("IdType", "ID Type is required.");
        if (string.IsNullOrWhiteSpace(doctor.IdentificationNumber))
            ModelState.AddModelError("IdentificationNumber", "ID Number is required.");
        if (string.IsNullOrWhiteSpace(doctor.CountryCode))
            ModelState.AddModelError("CountryCode", "Country code is required for OTP sign-in.");
        if (string.IsNullOrWhiteSpace(doctor.PhoneNumber))
            ModelState.AddModelError("PhoneNumber", "Mobile number is required for OTP sign-in.");
        if (doctor.DateOfBirth == default(DateOnly) || doctor.DateOfBirth > DateOnly.FromDateTime(DateTime.Now))
            ModelState.AddModelError("DateOfBirth", "Valid Date of Birth is required.");
        if (string.IsNullOrWhiteSpace(doctor.Gender))
            ModelState.AddModelError("Gender", "Gender is required.");
        if (string.IsNullOrWhiteSpace(doctor.DoctorType))
            ModelState.AddModelError("DoctorType", "Doctor Type is required.");
        if (string.IsNullOrWhiteSpace(doctor.LicenseNumber))
            ModelState.AddModelError("LicenseNumber", "License Registration is required.");

        try
        {
            if (_repository.Exists(doctor))
            {
                ModelState.AddModelError(string.Empty, "A doctor with the same details or ID already exists.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"[DOCTORS] Error checking existing doctors: {ex.Message}");
            ModelState.AddModelError(string.Empty, "Unable to verify doctor details. Please try again later.");
        }

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("[DOCTORS] Doctor creation failed — validation errors");
            return View(doctor);
        }

        try
        {
            // Handle profile image upload
            if (profileImageFile != null && profileImageFile.Length > 0)
            {
                if (profileImageFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(string.Empty, "Image size must not exceed 5MB.");
                    return View(doctor);
                }

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var fileExtension = Path.GetExtension(profileImageFile.FileName).ToLower();
                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError(string.Empty, "Only image files (JPG, PNG, GIF) are allowed.");
                    return View(doctor);
                }

                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "doctor-pictures");
                Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{doctor.IdentificationNumber}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await profileImageFile.CopyToAsync(fileStream);
                }

                doctor.ProfileImageUrl = $"/uploads/doctor-pictures/{fileName}";
            }

            _repository.Add(doctor);
            _logger.LogInformation($"[DOCTORS] Doctor created with ID: {doctor.Id}");
            TempData["Message"] = $"Doctor submitted successfully. Assigned ID: {doctor.Id}.";
            ModelState.Clear();
            return View(new Doctor());
        }
        catch (Exception ex)
        {
            _logger.LogError($"[DOCTORS] Error creating doctor: {ex.Message}");
            ModelState.AddModelError(string.Empty, $"Unable to save doctor. Error: {ex.Message}");
            return View(doctor);
        }
    }

    [HttpGet]
    public IActionResult Edit(string id)
    {
        _logger.LogInformation($"[DOCTORS] Edit doctor form accessed for ID: {id}");
        var doctor = _repository.GetById(id);
        if (doctor == null) return NotFound();
        return View(doctor);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Doctor doctor, IFormFile? profileImageFile)
    {
        doctor.FirstName = doctor.FirstName?.Trim() ?? string.Empty;
        doctor.LastName = doctor.LastName?.Trim() ?? string.Empty;
        doctor.IdType = doctor.IdType?.Trim() ?? string.Empty;
        doctor.IdentificationNumber = doctor.IdentificationNumber?.Trim() ?? string.Empty;
        doctor.CountryCode = doctor.CountryCode?.Trim() ?? string.Empty;
        doctor.PhoneNumber = doctor.PhoneNumber?.Trim() ?? string.Empty;
        doctor.Gender = doctor.Gender?.Trim() ?? string.Empty;
        doctor.DoctorType = doctor.DoctorType?.Trim() ?? string.Empty;
        doctor.LicenseNumber = doctor.LicenseNumber?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(doctor.FirstName))
            ModelState.AddModelError("FirstName", "First Name is required.");
        if (string.IsNullOrWhiteSpace(doctor.LastName))
            ModelState.AddModelError("LastName", "Last Name is required.");
        if (string.IsNullOrWhiteSpace(doctor.IdType))
            ModelState.AddModelError("IdType", "ID Type is required.");
        if (string.IsNullOrWhiteSpace(doctor.IdentificationNumber))
            ModelState.AddModelError("IdentificationNumber", "ID Number is required.");
        if (string.IsNullOrWhiteSpace(doctor.CountryCode))
            ModelState.AddModelError("CountryCode", "Country code is required for OTP sign-in.");
        if (string.IsNullOrWhiteSpace(doctor.PhoneNumber))
            ModelState.AddModelError("PhoneNumber", "Mobile number is required for OTP sign-in.");
        if (doctor.DateOfBirth == default(DateOnly) || doctor.DateOfBirth > DateOnly.FromDateTime(DateTime.Now))
            ModelState.AddModelError("DateOfBirth", "Valid Date of Birth is required.");
        if (string.IsNullOrWhiteSpace(doctor.Gender))
            ModelState.AddModelError("Gender", "Gender is required.");
        if (string.IsNullOrWhiteSpace(doctor.DoctorType))
            ModelState.AddModelError("DoctorType", "Doctor Type is required.");
        if (string.IsNullOrWhiteSpace(doctor.LicenseNumber))
            ModelState.AddModelError("LicenseNumber", "License Registration is required.");

        if (!ModelState.IsValid) return View(doctor);

        try
        {
            // Handle profile image upload
            if (profileImageFile != null && profileImageFile.Length > 0)
            {
                if (profileImageFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(string.Empty, "Image size must not exceed 5MB.");
                    return View(doctor);
                }

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var fileExtension = Path.GetExtension(profileImageFile.FileName).ToLower();
                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError(string.Empty, "Only image files (JPG, PNG, GIF) are allowed.");
                    return View(doctor);
                }

                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "doctor-pictures");
                Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{doctor.IdentificationNumber}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await profileImageFile.CopyToAsync(fileStream);
                }

                doctor.ProfileImageUrl = $"/uploads/doctor-pictures/{fileName}";
            }

            _repository.Update(doctor);
            _logger.LogInformation($"[DOCTORS] Doctor updated — ID: {doctor.Id}");
            TempData["Message"] = $"Doctor {doctor.FirstName} {doctor.LastName} updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError($"[DOCTORS] Error updating doctor: {ex.Message}");
            ModelState.AddModelError(string.Empty, $"Unable to update doctor. Error: {ex.Message}");
            return View(doctor);
        }
    }

    [HttpPost]
    public IActionResult Delete(string id)
    {
        _logger.LogInformation($"[DOCTORS] Deleting doctor ID: {id}");
        var doctor = _repository.GetById(id);
        if (doctor == null)
        {
            TempData["Error"] = $"Doctor with ID {id} was not found.";
            return RedirectToAction(nameof(Index));
        }
        _repository.Delete(id);
        TempData["Message"] = $"Doctor {doctor.FirstName} {doctor.LastName} with id {doctor.Id} is deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Export()
    {
        var doctors = _repository.GetAll();
        var csv = "Doctor ID,First Name,Last Name,Date of Birth,Gender,ID Type,Identification Number,License Number,Doctor Type\n";
        foreach (var d in doctors)
            csv += $"{d.Id},{d.FirstName},{d.LastName},{d.DateOfBirth:yyyy-MM-dd},{d.Gender},{d.IdType},{d.IdentificationNumber},{d.LicenseNumber},{d.DoctorType}\n";
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "doctors.csv");
    }
}
