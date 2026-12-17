using System.Net;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;

namespace O.DND.TA.VitalsPortal.Controllers;

public sealed class LoginController(
    ClinicalStaffApiClient staffApiClient,
    ILogger<LoginController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return HttpContext.Session.GetString("VitalsSessionToken") is null
            ? View()
            : RedirectToAction("Index", "Vitals");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestOtp(string staffId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(staffId))
        {
            ViewBag.Error = "Enter the Staff ID provided by your administrator.";
            return View("Index");
        }

        try
        {
            var response = await staffApiClient.RequestOtpAsync(
                staffId.Trim(),
                "NURSE,MEDICAL_ASSISTANT",
                cancellationToken);
            TempData["StaffId"] = staffId.Trim();
            TempData["MaskedPhone"] = response.MaskedPhone;
            TempData["DevelopmentOtp"] = response.DevelopmentOtp;
            return RedirectToAction(nameof(VerifyOtp));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Vitals Portal OTP request failed.");
            ViewBag.Error = exception.StatusCode switch
            {
                HttpStatusCode.NotFound => "Staff ID was not found or is inactive.",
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
                "NURSE,MEDICAL_ASSISTANT",
                cancellationToken);
            HttpContext.Session.SetString("VitalsStaffId", staff.StaffId);
            HttpContext.Session.SetString("VitalsStaffName", staff.StaffName);
            HttpContext.Session.SetString("VitalsStaffRole", staff.Role);
            HttpContext.Session.SetString("VitalsSessionToken", staff.SessionToken);
            return RedirectToAction("Index", "Vitals");
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            ViewBag.Error = "Invalid or expired code. Request a new code and try again.";
            ViewBag.StaffId = staffId;
            return View();
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Vitals Portal OTP verification failed.");
            ViewBag.Error = "Unable to verify the code. Please try again later.";
            ViewBag.StaffId = staffId;
            return View();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var token = HttpContext.Session.GetString("VitalsSessionToken");
        if (!string.IsNullOrWhiteSpace(token))
        {
            try
            {
                await staffApiClient.RevokeSessionAsync(token, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "Failed to revoke Vitals Portal API session.");
            }
        }

        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Index));
    }
}
