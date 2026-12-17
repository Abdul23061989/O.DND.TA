using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Services;

namespace O.DND.TA.PatientPortal.Controllers;

public class LoginController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly OtpService _otpService;
    private readonly ILogger<LoginController> _logger;

    public LoginController(PatientApiClient apiClient, OtpService otpService, ILogger<LoginController> logger)
    {
        _apiClient = apiClient;
        _otpService = otpService;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        _logger.LogInformation("[PATIENT_LOGIN] Patient login page accessed");
        ViewBag.CountryCode = "+91";
        if (HttpContext.Session.GetString("PatientId") != null)
        {
            _logger.LogInformation("[PATIENT_LOGIN] Patient already logged in, redirecting to profile");
            return RedirectToAction("Index", "Profile");
        }
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string cupid, string countryCode, string mobileNumber)
    {
        _logger.LogInformation("[PATIENT_LOGIN] Patient login attempt started");

        if (string.IsNullOrWhiteSpace(cupid) || string.IsNullOrWhiteSpace(countryCode) || string.IsNullOrWhiteSpace(mobileNumber))
        {
            ModelState.AddModelError(string.Empty, "CUPID, country code, and mobile number are required.");
            ViewBag.CountryCode = countryCode;
            return View("Index");
        }

        try
        {
            var patient = await _apiClient.GetByIdAsync(cupid);
            // Combine country code with mobile number for comparison
            var fullPhoneNumber = $"{countryCode}{mobileNumber}";
            var mobileOnly = mobileNumber;
            
            if (patient == null)
            {
                patient = await FindPatientByIdentifierAsync(cupid);
            }
            
            _logger.LogInformation("[PATIENT_LOGIN] Patient lookup completed. Patient found: {PatientFound}", patient is not null);
            
            if (patient != null)
            {
                var storedPhones = new[]
                {
                    patient.PhoneNumber,
                    $"{patient.CountryCode}{patient.PhoneNumber}"
                }
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToArray();

                if (storedPhones.Any(stored => ComparePhone(stored, fullPhoneNumber) || ComparePhone(stored, mobileOnly)))
                {
                    var otpKey = patient.Id;
                    var otp = _otpService.GenerateOtp(otpKey);
                    _logger.LogInformation("[PATIENT_LOGIN] OTP generated");
                    TempData["OtpHint"] = otp;
                    TempData["OtpIdentifier"] = otpKey;
                    return RedirectToAction("VerifyOtp");
                }
                else
                {
                    _logger.LogWarning("[PATIENT_LOGIN] Patient login failed because the registered phone did not match");
                }
            }
            else
            {
                _logger.LogWarning("[PATIENT_LOGIN] Patient login failed because no patient matched");
            }
            
            ModelState.AddModelError(string.Empty, "Invalid CUPID or mobile number. Please check and try again.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PATIENT_LOGIN] Error during login");
            ModelState.AddModelError(string.Empty, "An error occurred. Please try again later.");
        }

        ViewBag.CountryCode = countryCode;
        return View("Index");
    }

    private static bool ComparePhone(string? storedPhone, string submittedPhone)
    {
        if (string.IsNullOrWhiteSpace(storedPhone) || string.IsNullOrWhiteSpace(submittedPhone))
        {
            return false;
        }

        // Extract only digits from both phone numbers
        var storedDigits = new string(storedPhone.Where(char.IsDigit).ToArray()).Trim();
        var submittedDigits = new string(submittedPhone.Where(char.IsDigit).ToArray()).Trim();

        if (string.IsNullOrWhiteSpace(storedDigits) || string.IsNullOrWhiteSpace(submittedDigits))
        {
            return false;
        }

        // If stored is longer (has country code), compare the tail
        // If they're the same length, do direct comparison
        if (storedDigits.Length == submittedDigits.Length)
        {
            return string.Equals(storedDigits, submittedDigits, StringComparison.OrdinalIgnoreCase);
        }
        else if (submittedDigits.Length < storedDigits.Length)
        {
            // Submitted might be missing country code, compare the end
            return storedDigits.EndsWith(submittedDigits, StringComparison.OrdinalIgnoreCase);
        }
        else if (storedDigits.Length < submittedDigits.Length)
        {
            // Stored might be missing country code, compare the end
            return submittedDigits.EndsWith(storedDigits, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private async Task<O.DND.TA.PatientManagement.Shared.Models.Patient?> FindPatientByIdentifierAsync(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return null;
        }

        var normalized = identifier.Trim();

        // Try direct CUPID lookup first
        var patient = await _apiClient.GetByIdAsync(normalized);
        if (patient != null)
        {
            return patient;
        }

        // Normalize digits for flexible phone matching (handles +91 vs 919876543210 vs 9876543210)
        var normalizedDigits = new string(normalized.Where(char.IsDigit).ToArray());

        var allPatients = await _apiClient.GetAllAsync();
        foreach (var p in allPatients)
        {
            var stored = p.PhoneNumber ?? string.Empty;
            var storedDigits = new string(stored.Where(char.IsDigit).ToArray());

            // Exact id match
            if (!string.IsNullOrWhiteSpace(p.Id) && string.Equals(p.Id.Trim(), normalized, StringComparison.OrdinalIgnoreCase))
            {
                return p;
            }

            // If both have digits, try flexible comparison
            if (!string.IsNullOrWhiteSpace(storedDigits) && !string.IsNullOrWhiteSpace(normalizedDigits))
            {
                if (storedDigits == normalizedDigits) return p;
                if (storedDigits.EndsWith(normalizedDigits, StringComparison.OrdinalIgnoreCase)) return p;
                if (normalizedDigits.EndsWith(storedDigits, StringComparison.OrdinalIgnoreCase)) return p;
            }

            // Fallback to raw string compare (covers formats with separators)
            if (!string.IsNullOrWhiteSpace(p.PhoneNumber) && string.Equals(p.PhoneNumber.Trim(), normalized, StringComparison.OrdinalIgnoreCase))
            {
                return p;
            }
        }

        return null;
    }

    [HttpGet]
    public IActionResult SendOtp()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> SendOtp(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            ViewBag.Error = "Please provide your CUPID or mobile number.";
            return View();
        }

        try
        {
            // Check if patient exists by CUPID or phone number
            var patient = await FindPatientByIdentifierAsync(identifier);
            if (patient == null)
            {
                ViewBag.Error = "Patient not found.";
                return View();
            }

            var otp = _otpService.GenerateOtp(identifier);
            _logger.LogInformation("[PATIENT_LOGIN] OTP generated");
            // In a real system, send via SMS/Email here. For now we display a tiny hint.
            TempData["OtpHint"] = otp;
            TempData["OtpIdentifier"] = identifier;
            return RedirectToAction("VerifyOtp");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PATIENT_LOGIN] Error generating OTP");
            ViewBag.Error = "An error occurred. Please try again later.";
            return View();
        }
    }

    [HttpGet]
    public IActionResult VerifyOtp()
    {
        ViewBag.Identifier = TempData["OtpIdentifier"] as string;
        ViewBag.OtpHint = TempData["OtpHint"] as string; // only for development/testing
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> VerifyOtp(string identifier, string otp)
    {
        if (_otpService.VerifyOtp(identifier, otp))
        {
            try
            {
                var patient = await FindPatientByIdentifierAsync(identifier);
                if (patient != null)
                {
                    HttpContext.Session.SetString("PatientId", patient.Id);
                    HttpContext.Session.SetString("PatientName", $"{patient.FirstName} {patient.LastName}");
                    HttpContext.Session.SetString("PatientEmail", patient.Email ?? "");
                    _logger.LogInformation("[PATIENT_LOGIN] OTP verified");
                    return RedirectToAction("Index", "Profile");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PATIENT_LOGIN] Error verifying OTP");
            }
        }
        ViewBag.Error = "Invalid or expired OTP";
        ViewBag.Identifier = identifier;
        return View();
    }

    [HttpGet]
    public IActionResult Logout()
    {
        _logger.LogInformation("[PATIENT_LOGIN] Patient logout initiated");
        HttpContext.Session.Clear();
        return RedirectToAction("Index");
    }
}
