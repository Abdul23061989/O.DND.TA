using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientManagement.Controllers;

public class LoginController : Controller
{
    private readonly ILogger<LoginController> _logger;

    public LoginController(ILogger<LoginController> logger)
    {
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        _logger.LogInformation("[LOGIN] Login page accessed");
        if (HttpContext.Session.GetString("User") != null)
        {
            _logger.LogInformation("[LOGIN] User already logged in, redirecting to Home");
            return RedirectToAction("Index", "Home");
        }
        return View();
    }

    [HttpPost]
    public IActionResult Index(string username, string password)
    {
        _logger.LogInformation($"[LOGIN] Login attempt with username: {username}");
        if (username == "admin" && password == "admin")
        {
            _logger.LogInformation("[LOGIN] Login successful for admin user");
            HttpContext.Session.SetString("User", username);
            return RedirectToAction("Index", "Home");
        }
        _logger.LogWarning($"[LOGIN] Failed login attempt with username: {username}");
        ViewBag.Error = "Invalid credentials";
        return View();
    }

    public IActionResult Logout()
    {
        var user = HttpContext.Session.GetString("User");
        _logger.LogInformation($"[LOGIN] User {user} logged out");
        HttpContext.Session.Remove("User");
        return RedirectToAction("Index");
    }
}