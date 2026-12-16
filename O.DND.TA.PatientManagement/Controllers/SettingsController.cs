using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientManagement.Controllers;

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
        _logger.LogInformation("[SETTINGS] Settings page accessed");
        var user = HttpContext.Session.GetString("User");
        if (string.IsNullOrEmpty(user))
        {
            return RedirectToAction("Index", "Login");
        }

        var currentTheme = HttpContext.Session.GetString("Theme") ?? "light";
        var profileImageUrl = HttpContext.Session.GetString("ProfileImageUrl") ?? "/images/default-profile.svg";
        
        ViewBag.CurrentTheme = currentTheme;
        ViewBag.ProfileImageUrl = profileImageUrl;
        
        return View();
    }

    [HttpPost]
    public IActionResult ChangeTheme(string theme)
    {
        _logger.LogInformation($"[SETTINGS] Theme changed to: {theme}");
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
        _logger.LogInformation($"[SETTINGS] Primary color changed to: {color}");
        var user = HttpContext.Session.GetString("User");

        if (string.IsNullOrEmpty(user))
        {
            _logger.LogWarning("[SETTINGS] Unauthorized color change attempt");
            return RedirectToAction("Index", "Login");
        }

        if (string.IsNullOrEmpty(color) || color.Length < 3)
        {
            TempData["Error"] = "Invalid color selection.";
            return RedirectToAction("Index");
        }

        // Store primary color and calculate contrast colors
        HttpContext.Session.SetString("PrimaryColor", color);
        
        // Calculate luminance to determine if we need light or dark text
        var contrastTextColor = GetContrastTextColor(color);
        HttpContext.Session.SetString("ContrastTextColor", contrastTextColor);
        
        // Set header background to primary color with white text
        HttpContext.Session.SetString("HeaderBgColor", color);
        HttpContext.Session.SetString("HeaderTextColor", "#ffffff");
        
        // Set sidebar text to white and darken sidebar if needed for contrast
        HttpContext.Session.SetString("SidebarTextColor", "#cbd5e1");
        
        _logger.LogInformation($"[SETTINGS] Color changed for user: {user}. Contrast colors: {contrastTextColor}");
        TempData["Message"] = "Color theme updated successfully. Page will refresh to apply changes.";
        return RedirectToAction("Index");
    }

    /// <summary>
    /// Calculate if a color is light or dark and return appropriate contrast text color
    /// </summary>
    private string GetContrastTextColor(string hexColor)
    {
        // Remove # if present
        hexColor = hexColor.TrimStart('#');
        
        // Parse hex to RGB
        int r = Convert.ToInt32(hexColor.Substring(0, 2), 16);
        int g = Convert.ToInt32(hexColor.Substring(2, 2), 16);
        int b = Convert.ToInt32(hexColor.Substring(4, 2), 16);
        
        // Calculate luminance using the relative luminance formula
        double luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
        
        // Return black text for light colors, white for dark colors
        return luminance > 0.5 ? "#000000" : "#ffffff";
    }

    [HttpPost]
    public async Task<IActionResult> UploadProfilePicture(IFormFile profileImage)
    {
        _logger.LogInformation("[SETTINGS] Profile picture upload started");
        var user = HttpContext.Session.GetString("User");

        if (profileImage == null || profileImage.Length == 0)
        {
            TempData["Error"] = "Please select an image file.";
            return RedirectToAction("Index");
        }

        // Validate file size (max 5MB)
        if (profileImage.Length > 5 * 1024 * 1024)
        {
            TempData["Error"] = "Image size must not exceed 5MB.";
            return RedirectToAction("Index");
        }

        // Validate file type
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

            var fileName = $"{user}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await profileImage.CopyToAsync(fileStream);
            }

            var imageUrl = $"/uploads/profile-pictures/{fileName}";
            HttpContext.Session.SetString("ProfileImageUrl", imageUrl);
            ViewBag.ProfileImageUrl = imageUrl;

            _logger.LogInformation($"[SETTINGS] Profile picture uploaded successfully for user: {user}");
            TempData["Message"] = "Profile picture updated successfully.";
        }
        catch (Exception ex)
        {
            _logger.LogError($"[SETTINGS] Error uploading profile picture: {ex.Message}");
            TempData["Error"] = "Error uploading image. Please try again.";
        }

        return RedirectToAction("Index");
    }
}
