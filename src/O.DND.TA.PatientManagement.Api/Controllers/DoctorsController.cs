using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.PatientManagement.Shared.Services;
using O.DND.TA.PatientManagement.Api.Services;
using System.Text.Json;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("api")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorRepository _repository;
    private readonly OtpService _otpService;
    private readonly DoctorSessionService _doctorSessions;
    private readonly bool _developmentOtpEnabled;

    public DoctorsController(
        IDoctorRepository repository,
        OtpService otpService,
        DoctorSessionService doctorSessions,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        _repository = repository;
        _otpService = otpService;
        _doctorSessions = doctorSessions;
        _developmentOtpEnabled = environment.IsDevelopment() ||
            configuration.GetValue<bool>("EnableDevelopmentOtp");
    }

    [HttpGet("doctors")]
    public IActionResult GetDoctors() => Content(JsonSerializer.Serialize(_repository.GetAll()), "application/json");

    [HttpGet("GetDoctor/{id}")]
    public ActionResult<Doctor> GetDoctor(string id)
    {
        var doctor = _repository.GetById(id);
        return doctor is null ? NotFound() : Ok(doctor);
    }

    [HttpPost("doctors/request-otp")]
    public ActionResult<DoctorOtpRequestResponse> RequestOtp(DoctorOtpRequest request)
    {
        var matches = FindByIdentifier(request.Identifier);
        if (matches.Count != 1)
        {
            return NotFound(new { message = "Doctor could not be identified. Check the ID and try again." });
        }

        var doctor = matches[0];
        if (string.IsNullOrWhiteSpace(doctor.PhoneNumber) || string.IsNullOrWhiteSpace(doctor.CountryCode))
        {
            return BadRequest(new { message = "A registered country code and mobile number are required for OTP sign-in." });
        }

        if (!_developmentOtpEnabled)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "OTP delivery is not configured. Contact the administrator."
            });
        }

        var otp = _otpService.GenerateOtp(doctor.Id);
        var phoneDigits = new string($"{doctor.CountryCode}{doctor.PhoneNumber}".Where(char.IsDigit).ToArray());
        var maskedPhone = phoneDigits.Length > 2
            ? $"+{new string('*', phoneDigits.Length - 2)}{phoneDigits[^2..]}"
            : "registered mobile";

        return Ok(new DoctorOtpRequestResponse(maskedPhone, otp));
    }

    [HttpPost("doctors/verify-otp")]
    public ActionResult<DoctorLoginResponse> VerifyOtp(DoctorOtpVerifyRequest request)
    {
        var matches = FindByIdentifier(request.Identifier);
        if (matches.Count != 1 || !_otpService.VerifyOtp(matches[0].Id, request.Otp))
        {
            return Unauthorized(new { message = "Invalid or expired OTP." });
        }

        var doctor = matches[0];
        var sessionToken = _doctorSessions.Create(doctor.Id);
        return Ok(new DoctorLoginResponse(doctor.Id, doctor.FullName, sessionToken));
    }

    [HttpPost("doctors/logout")]
    public IActionResult Logout([FromHeader(Name = "X-Doctor-Session")] string? sessionToken)
    {
        _doctorSessions.Revoke(sessionToken);
        return NoContent();
    }

    private List<Doctor> FindByIdentifier(string identifier)
    {
        var normalized = identifier.Trim();
        return _repository.GetAll()
            .Where(doctor =>
                string.Equals(doctor.Id.Trim(), normalized, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(doctor.IdentificationNumber.Trim(), normalized, StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToList();
    }

    [HttpPost("PostDoctor")]
    public IActionResult PostDoctor(Doctor doctor)
    {
        if (doctor is null) return BadRequest();
        if (_repository.Exists(doctor)) return Conflict("Doctor already exists.");

        _repository.Add(doctor);
        return CreatedAtAction(nameof(GetDoctor), new { id = doctor.Id }, doctor);
    }

    [HttpPut("UpdateDoctor")]
    public IActionResult UpdateDoctor(Doctor doctor)
    {
        if (doctor is null || string.IsNullOrWhiteSpace(doctor.Id)) return BadRequest();

        var existing = _repository.GetById(doctor.Id);
        if (existing is null) return NotFound();

        _repository.Update(doctor);
        return NoContent();
    }

    [HttpDelete("DeleteDoctor/{id}")]
    public IActionResult DeleteDoctor(string id)
    {
        var existing = _repository.GetById(id);
        if (existing is null) return NotFound();

        _repository.Delete(id);
        return NoContent();
    }
}
