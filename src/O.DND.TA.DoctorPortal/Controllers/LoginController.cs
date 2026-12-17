using System.Net;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.DoctorPortal.Controllers;

public class LoginController : Controller
{
    private readonly DoctorApiClient _doctorApiClient;
    private readonly ILogger<LoginController> _logger;

    public LoginController(DoctorApiClient doctorApiClient, ILogger<LoginController> logger)
    {
        _doctorApiClient = doctorApiClient;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        if (HttpContext.Session.GetString("DoctorId") is not null)
        {
            return RedirectToAction("Index", "Appointments");
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestOtp(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            ViewBag.Error = "Enter your Doctor ID or registered government ID.";
            return View("Index");
        }

        try
        {
            var response = await _doctorApiClient.RequestOtpAsync(identifier.Trim());
            TempData["DoctorIdentifier"] = identifier.Trim();
            TempData["MaskedPhone"] = response.MaskedPhone;
            TempData["DevelopmentOtp"] = response.DevelopmentOtp;
            return RedirectToAction(nameof(VerifyOtp));
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "[DOCTOR_LOGIN] OTP request failed");
            ViewBag.Error = ex.StatusCode switch
            {
                HttpStatusCode.NotFound => "Doctor could not be identified. Check the ID and try again.",
                HttpStatusCode.BadRequest => "A registered mobile number is required for OTP sign-in. Contact the administrator.",
                HttpStatusCode.ServiceUnavailable => "OTP delivery is not configured for this environment.",
                _ => "Unable to request an OTP. Please try again later."
            };
            return View("Index");
        }
    }

    [HttpGet]
    public IActionResult VerifyOtp()
    {
        var identifier = TempData["DoctorIdentifier"] as string;
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Identifier = identifier;
        ViewBag.MaskedPhone = TempData["MaskedPhone"] as string;
        ViewBag.DevelopmentOtp = TempData["DevelopmentOtp"] as string;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(string identifier, string otp)
    {
        if (string.IsNullOrWhiteSpace(identifier) ||
            string.IsNullOrWhiteSpace(otp) ||
            otp.Length != 6 ||
            !otp.All(char.IsDigit))
        {
            ViewBag.Error = "Enter the six-digit OTP.";
            ViewBag.Identifier = identifier;
            return View();
        }

        try
        {
            var doctor = await _doctorApiClient.VerifyOtpAsync(identifier, otp);
            HttpContext.Session.SetString("DoctorId", doctor.DoctorId);
            HttpContext.Session.SetString("DoctorName", doctor.DoctorName);
            HttpContext.Session.SetString("DoctorSessionToken", doctor.SessionToken);
            return RedirectToAction("Index", "Appointments");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            ViewBag.Error = "Invalid or expired OTP. Request a new code and try again.";
            ViewBag.Identifier = identifier;
            return View();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[DOCTOR_LOGIN] OTP verification request failed");
            ViewBag.Error = "Unable to verify the OTP. Please try again later.";
            ViewBag.Identifier = identifier;
            return View();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var sessionToken = HttpContext.Session.GetString("DoctorSessionToken");
        if (!string.IsNullOrWhiteSpace(sessionToken))
        {
            try
            {
                await _doctorApiClient.RevokeSessionAsync(sessionToken);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "[DOCTOR_LOGIN] Failed to revoke doctor API session");
            }
        }

        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Index));
    }
}
