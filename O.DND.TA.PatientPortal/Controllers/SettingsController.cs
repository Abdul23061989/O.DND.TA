using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientPortal.Controllers;

public class SettingsController : Controller
{
    private readonly ILogger<SettingsController> _logger;
    private readonly IWebHostEnvironment _env;

    public SettingsController(ILogger<SettingsController> logger, IWebHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    [HttpGet]
    public IActionResult Index()
    {
        _logger.LogInformation("[PATIENT_SETTINGS] Settings page accessed");
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrEmpty(patientId))
        {
            return RedirectToAction("Index", "Login");
        }

        var currentTheme = HttpContext.Session.GetString("Theme") ?? "light";
        var currentColor = HttpContext.Session.GetString("PrimaryColor") ?? "#2ec4b6";
        var profileImageUrl = HttpContext.Session.GetString("ProfileImageUrl") ?? "/images/default-profile.svg";
        
        ViewBag.CurrentTheme = currentTheme;
        ViewBag.CurrentColor = currentColor;
        ViewBag.ProfileImageUrl = profileImageUrl;
        
        return View();
    }

    [HttpPost]
    public IActionResult ChangeTheme(string theme)
    {
        _logger.LogInformation($"[PATIENT_SETTINGS] Theme changed to: {theme}");
        if (theme == "dark" || theme == "light")
        {
            HttpContext.Session.SetString("Theme", theme);
            TempData["Message"] = $"Theme changed to {theme} mode successfully.";
        }
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult ChangeColor(string color)
    {
        _logger.LogInformation($"[PATIENT_SETTINGS] Primary color changed to: {color}");
        var patientId = HttpContext.Session.GetString("PatientId");

        if (string.IsNullOrEmpty(patientId))
        {
            _logger.LogWarning("[PATIENT_SETTINGS] Unauthorized color change attempt");
            return RedirectToAction("Index", "Login");
        }

        if (string.IsNullOrEmpty(color) || color.Length < 3)
        {
            TempData["Error"] = "Invalid color selection.";
            return RedirectToAction("Index");
        }

        HttpContext.Session.SetString("PrimaryColor", color);
        
        // Calculate luminance to determine if we need light or dark text
        var contrastTextColor = GetContrastTextColor(color);
        HttpContext.Session.SetString("ContrastTextColor", contrastTextColor);
        
        HttpContext.Session.SetString("HeaderBgColor", color);
        HttpContext.Session.SetString("HeaderTextColor", "#ffffff");
        
        _logger.LogInformation($"[PATIENT_SETTINGS] Color changed for patient: {patientId}");
        TempData["Message"] = "Color theme updated successfully.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> UploadProfilePicture(IFormFile profileImage)
    {
        _logger.LogInformation("[PATIENT_SETTINGS] Profile picture upload started");
        var patientId = HttpContext.Session.GetString("PatientId");

        if (profileImage == null || profileImage.Length == 0)
        {
            TempData["Error"] = "Please select an image file.";
            return RedirectToAction("Index");
        }

        if (profileImage.Length > 5 * 1024 * 1024)
        {
            TempData["Error"] = "Image size must not exceed 5MB.";
            return RedirectToAction("Index");
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
        var fileExtension = Path.GetExtension(profileImage.FileName).ToLower();
        if (!allowedExtensions.Contains(fileExtension))
        {
            TempData["Error"] = "Only image files (JPG, PNG, GIF) are allowed.";
            return RedirectToAction("Index");
        }

        try
        {
            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "profile-pictures");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"patient_{patientId}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await profileImage.CopyToAsync(fileStream);
            }

            var imageUrl = $"/uploads/profile-pictures/{fileName}";
            HttpContext.Session.SetString("ProfileImageUrl", imageUrl);
            ViewBag.ProfileImageUrl = imageUrl;

            _logger.LogInformation($"[PATIENT_SETTINGS] Profile picture uploaded successfully for patient: {patientId}");
            TempData["Message"] = "Profile picture updated successfully.";
        }
        catch (Exception ex)
        {
            _logger.LogError($"[PATIENT_SETTINGS] Error uploading profile picture: {ex.Message}");
            TempData["Error"] = "Error uploading image. Please try again.";
        }

        return RedirectToAction("Index");
    }

    private string GetContrastTextColor(string hexColor)
    {
        hexColor = hexColor.TrimStart('#');
        int r = Convert.ToInt32(hexColor.Substring(0, 2), 16);
        int g = Convert.ToInt32(hexColor.Substring(2, 2), 16);
        int b = Convert.ToInt32(hexColor.Substring(4, 2), 16);
        
        double luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
        return luminance > 0.5 ? "#000000" : "#ffffff";
    }
}
