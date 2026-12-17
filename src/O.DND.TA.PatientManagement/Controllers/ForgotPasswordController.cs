using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientManagement.Controllers;

public class ForgotPasswordController : Controller
{
    private readonly ILogger<ForgotPasswordController> _logger;

    public ForgotPasswordController(ILogger<ForgotPasswordController> logger)
    {
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        _logger.LogInformation("[FORGOT PASSWORD] Forgot password page accessed");
        return View();
    }

    [HttpPost]
    public IActionResult ResetPassword(string newPassword, string confirmPassword)
    {
        _logger.LogInformation("[FORGOT PASSWORD] Password reset attempt");

        // Validation
        if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
        {
            ViewBag.Error = "Both password fields are required.";
            return View("Index");
        }

        if (newPassword.Length < 6)
        {
            ViewBag.Error = "Password must be at least 6 characters long.";
            return View("Index");
        }

        if (newPassword != confirmPassword)
        {
            ViewBag.Error = "Passwords do not match.";
            return View("Index");
        }

        // Store new password in session (in a real scenario, this would be saved to a database)
        HttpContext.Session.SetString("AdminPassword", newPassword);
        _logger.LogInformation("[FORGOT PASSWORD] Password reset successful");
        TempData["Message"] = "Password has been reset successfully. Please login with your new password.";
        return RedirectToAction("Index", "Login");
    }
}
