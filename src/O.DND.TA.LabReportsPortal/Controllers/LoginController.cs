using System.Net;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.LabReportsPortal.Controllers;

public sealed class LoginController(
    ClinicalStaffApiClient staffApiClient,
    ILogger<LoginController> logger) : Controller
{
    private const string LabTechnicianRole = "LAB_TECHNICIAN";

    [HttpGet]
    public IActionResult Index()
    {
        var signedIn = string.Equals(
            HttpContext.Session.GetString("LabTechRole"),
            LabTechnicianRole,
            StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(HttpContext.Session.GetString("LabTechSessionToken"));
        return signedIn ? RedirectToAction("Index", "Reports") : View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestOtp(string staffId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(staffId))
        {
            ViewBag.Error = "Enter your LabTechID.";
            return View("Index");
        }

        try
        {
            var response = await staffApiClient.RequestOtpAsync(
                staffId.Trim(),
                LabTechnicianRole,
                cancellationToken);
            TempData["StaffId"] = staffId.Trim();
            TempData["MaskedPhone"] = response.MaskedPhone;
            TempData["DevelopmentOtp"] = response.DevelopmentOtp;
            return RedirectToAction(nameof(VerifyOtp));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Lab Reports Portal OTP request failed.");
            ViewBag.Error = exception.StatusCode switch
            {
                HttpStatusCode.NotFound => "LabTechID was not found or is inactive.",
                HttpStatusCode.ServiceUnavailable => "OTP delivery is not configured for this environment.",
                _ => "Unable to request a sign-in code. Please try again."
            };
            return View("Index");
        }
    }

    [HttpGet]
    public IActionResult VerifyOtp()
    {
        var staffId = TempData.Peek("StaffId") as string;
        if (string.IsNullOrWhiteSpace(staffId))
        {
            return RedirectToAction(nameof(Index));
        }

        ViewBag.StaffId = staffId;
        ViewBag.MaskedPhone = TempData.Peek("MaskedPhone") as string;
        ViewBag.DevelopmentOtp = TempData.Peek("DevelopmentOtp") as string;
        return View();
    }

    [HttpGet]
    public IActionResult Error()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(
        string staffId,
        string otp,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(staffId) ||
            string.IsNullOrWhiteSpace(otp) ||
            otp.Length != 6 ||
            !otp.All(char.IsDigit))
        {
            ViewBag.Error = "Enter the six-digit code.";
            ViewBag.StaffId = staffId;
            return View();
        }

        try
        {
            var staff = await staffApiClient.VerifyOtpAsync(
                staffId.Trim(),
                otp,
                LabTechnicianRole,
                cancellationToken);
            HttpContext.Session.SetString("LabTechID", staff.StaffId);
            HttpContext.Session.SetString("LabTechName", staff.StaffName);
            HttpContext.Session.SetString("LabTechRole", staff.Role);
            HttpContext.Session.SetString("LabTechSessionToken", staff.SessionToken);
            return RedirectToAction("Index", "Reports");
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            ViewBag.Error = "Invalid or expired code. Request a new code and try again.";
            ViewBag.StaffId = staffId;
            return View();
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Lab Reports Portal OTP verification failed.");
            ViewBag.Error = "Unable to verify the code. Please try again later.";
            ViewBag.StaffId = staffId;
            return View();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var token = HttpContext.Session.GetString("LabTechSessionToken");
        if (!string.IsNullOrWhiteSpace(token))
        {
            try
            {
                await staffApiClient.RevokeSessionAsync(token, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "Failed to revoke Lab Reports Portal API session.");
            }
        }

        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Index));
    }
}
