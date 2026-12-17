using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Api.Services;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.PatientManagement.Shared.Services;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("api/clinical-staff")]
public sealed class ClinicalStaffController(
    IClinicalStaffRepository repository,
    OtpService otpService,
    ClinicalStaffSessionService sessions,
    IWebHostEnvironment environment,
    IConfiguration configuration) : ControllerBase
{
    private readonly bool _developmentOtpEnabled = environment.IsDevelopment() ||
        configuration.GetValue<bool>("EnableDevelopmentOtp");

    /// <summary>Lists clinical staff accounts for the authenticated admin UI.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ClinicalStaffResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? roles,
        [FromHeader(Name = "X-Admin-Portal-Key")] string? adminKey,
        CancellationToken cancellationToken)
    {
        if (!IsValidAdminKey(adminKey))
        {
            return Unauthorized();
        }

        var requestedRoles = roles?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizeRole)
            .ToArray();
        if (requestedRoles?.Any(role => role is null) == true)
        {
            return BadRequest(new { message = "One or more requested staff roles are invalid." });
        }

        var allowedRoles = requestedRoles?.ToHashSet(StringComparer.Ordinal);
        var staff = (await repository.GetAllAsync(cancellationToken))
            .Where(item => item.IsActive && (allowedRoles is null || allowedRoles.Contains(item.Role)))
            .ToList();
        return Ok(staff.Select(ToResponse).ToList());
    }

    /// <summary>Creates a Nurse, Medical Assistant, or Lab Technician account.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ClinicalStaffResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateClinicalStaffRequest request,
        [FromHeader(Name = "X-Admin-Portal-Key")] string? adminKey,
        CancellationToken cancellationToken)
    {
        if (!IsValidAdminKey(adminKey))
        {
            return Unauthorized();
        }

        var role = NormalizeRole(request.Role);
        if (role is null)
        {
            return BadRequest(new { message = "Role must be NURSE, MEDICAL_ASSISTANT, or LAB_TECHNICIAN." });
        }

        var idType = request.IdType.Trim();
        var identificationNumber = request.IdentificationNumber.Trim();
        if (await repository.ExistsAsync(idType, identificationNumber, null, cancellationToken))
        {
            return Conflict(new { message = "A clinical staff member with this ID already exists." });
        }

        var staff = new ClinicalStaff
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Role = role,
            IdType = idType,
            IdentificationNumber = identificationNumber,
            CountryCode = request.CountryCode.Trim(),
            PhoneNumber = request.PhoneNumber.Trim()
        };

        await repository.AddAsync(staff, cancellationToken);
        var response = ToResponse(staff);
        return CreatedAtAction(nameof(GetById), new { id = staff.Id }, response);
    }

    /// <summary>Gets a clinical staff account by its assigned portal ID.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ClinicalStaffResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        string id,
        [FromHeader(Name = "X-Admin-Portal-Key")] string? adminKey,
        CancellationToken cancellationToken)
    {
        if (!IsValidAdminKey(adminKey))
        {
            return Unauthorized();
        }

        var staff = await repository.GetByIdAsync(id, cancellationToken);
        return staff is null || !staff.IsActive ? NotFound() : Ok(ToResponse(staff));
    }

    /// <summary>Updates an active clinical staff account.</summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ClinicalStaffResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        string id,
        [FromBody] UpdateClinicalStaffRequest request,
        [FromHeader(Name = "X-Admin-Portal-Key")] string? adminKey,
        CancellationToken cancellationToken)
    {
        if (!IsValidAdminKey(adminKey))
        {
            return Unauthorized();
        }

        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null || !existing.IsActive)
        {
            return NotFound();
        }

        var role = NormalizeRole(request.Role);
        if (role is null)
        {
            return BadRequest(new { message = "Role must be NURSE, MEDICAL_ASSISTANT, or LAB_TECHNICIAN." });
        }

        var idType = request.IdType.Trim();
        var identificationNumber = request.IdentificationNumber.Trim();
        if (await repository.ExistsAsync(idType, identificationNumber, id, cancellationToken))
        {
            return Conflict(new { message = "A clinical staff member with this ID already exists." });
        }

        existing.FirstName = request.FirstName.Trim();
        existing.LastName = request.LastName.Trim();
        existing.Role = role;
        existing.IdType = idType;
        existing.IdentificationNumber = identificationNumber;
        existing.CountryCode = request.CountryCode.Trim();
        existing.PhoneNumber = request.PhoneNumber.Trim();

        if (!await repository.UpdateAsync(existing, cancellationToken))
        {
            return NotFound();
        }

        sessions.RevokeStaffSessions(id);
        otpService.Revoke($"clinical-staff:{id}");
        return Ok(ToResponse(existing));
    }

    /// <summary>Deactivates a clinical staff account while preserving vital attribution.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        string id,
        [FromHeader(Name = "X-Admin-Portal-Key")] string? adminKey,
        CancellationToken cancellationToken)
    {
        if (!IsValidAdminKey(adminKey))
        {
            return Unauthorized();
        }

        if (!await repository.DeactivateAsync(id, cancellationToken))
        {
            return NotFound();
        }

        sessions.RevokeStaffSessions(id);
        otpService.Revoke($"clinical-staff:{id}");
        return NoContent();
    }

    /// <summary>Requests a one-time sign-in code for an active clinical staff member.</summary>
    [HttpPost("request-otp")]
    [ProducesResponseType(typeof(ClinicalStaffOtpRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> RequestOtp(
        [FromBody] ClinicalStaffOtpRequest request,
        [FromQuery] string? roles,
        CancellationToken cancellationToken)
    {
        var staff = await repository.GetByIdAsync(
            request.StaffId.Trim().ToUpperInvariant(),
            cancellationToken);
        if (staff is null || !staff.IsActive || !MatchesRoles(staff.Role, roles))
        {
            return NotFound(new { message = "Staff ID was not found or is inactive." });
        }

        if (!_developmentOtpEnabled)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "OTP delivery is not configured. Contact the administrator."
            });
        }

        var otp = otpService.GenerateOtp($"clinical-staff:{staff.Id}");
        return Ok(new ClinicalStaffOtpRequestResponse(MaskPhone(staff.CountryCode, staff.PhoneNumber), otp));
    }

    /// <summary>Verifies the sign-in code and starts a Nurse or Medical Assistant session.</summary>
    [HttpPost("verify-otp")]
    [ProducesResponseType(typeof(ClinicalStaffLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyOtp(
        [FromBody] ClinicalStaffOtpVerifyRequest request,
        [FromQuery] string? roles,
        CancellationToken cancellationToken)
    {
        var staff = await repository.GetByIdAsync(
            request.StaffId.Trim().ToUpperInvariant(),
            cancellationToken);
        if (staff is null || !staff.IsActive || !MatchesRoles(staff.Role, roles) ||
            !otpService.VerifyOtp($"clinical-staff:{staff.Id}", request.Otp))
        {
            return Unauthorized(new { message = "Invalid or expired OTP." });
        }

        var staffName = $"{staff.FirstName} {staff.LastName}";
        var token = sessions.Create(staff.Id, staffName, staff.Role);
        return Ok(new ClinicalStaffLoginResponse(
            staff.Id,
            staffName,
            staff.Role,
            token));
    }

    /// <summary>Ends a clinical staff session.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout([FromHeader(Name = "X-Vitals-Session")] string? sessionToken)
    {
        sessions.Revoke(sessionToken);
        return NoContent();
    }

    private bool IsValidAdminKey(string? suppliedKey)
    {
        var configuredKey = configuration["ClinicalStaffAdminKey"];
        if (string.IsNullOrEmpty(configuredKey) || string.IsNullOrEmpty(suppliedKey))
        {
            return false;
        }

        var configuredBytes = Encoding.UTF8.GetBytes(configuredKey);
        var suppliedBytes = Encoding.UTF8.GetBytes(suppliedKey);
        return configuredBytes.Length == suppliedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(configuredBytes, suppliedBytes);
    }

    private static string? NormalizeRole(string role) => role.Trim().ToUpperInvariant() switch
    {
        "NURSE" => "NURSE",
        "MEDICAL_ASSISTANT" or "MEDICAL ASSISTANT" => "MEDICAL_ASSISTANT",
        "LAB_TECHNICIAN" or "LAB TECHNICIAN" or "LABTECHNICIAN" => "LAB_TECHNICIAN",
        _ => null
    };

    private static bool MatchesRoles(string staffRole, string? roles)
    {
        if (string.IsNullOrWhiteSpace(roles))
        {
            return true;
        }

        return roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizeRole)
            .Any(role => string.Equals(role, staffRole, StringComparison.Ordinal));
    }

    private static string MaskPhone(string countryCode, string phoneNumber)
    {
        var digits = new string($"{countryCode}{phoneNumber}".Where(char.IsDigit).ToArray());
        return digits.Length > 2
            ? $"+{new string('*', digits.Length - 2)}{digits[^2..]}"
            : "registered mobile";
    }

    private static ClinicalStaffResponse ToResponse(ClinicalStaff staff) => new(
        staff.Id,
        staff.FirstName,
        staff.LastName,
        staff.Role,
        staff.IdType,
        staff.IdentificationNumber,
        staff.CountryCode,
        staff.PhoneNumber,
        staff.IsActive);
}
