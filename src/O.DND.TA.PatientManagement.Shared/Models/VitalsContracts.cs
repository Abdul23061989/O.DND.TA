using System.ComponentModel.DataAnnotations;

namespace O.DND.TA.PatientManagement.Shared.Models;

/// <summary>Clinical staff member created by an administrator.</summary>
public sealed record ClinicalStaffResponse(
    string Id,
    string FirstName,
    string LastName,
    string Role,
    string IdType,
    string IdentificationNumber,
    string CountryCode,
    string PhoneNumber,
    bool IsActive);

/// <summary>Details for creating a Nurse or Medical Assistant account.</summary>
public sealed record CreateClinicalStaffRequest
{
    [Required, MaxLength(100)]
    public required string FirstName { get; init; }

    [Required, MaxLength(100)]
    public required string LastName { get; init; }

    [Required]
    public required string Role { get; init; }

    [Required, MaxLength(40)]
    public required string IdType { get; init; }

    [Required, MaxLength(100)]
    public required string IdentificationNumber { get; init; }

    [Required, MaxLength(8)]
    public required string CountryCode { get; init; }

    [Required, MaxLength(24)]
    public required string PhoneNumber { get; init; }
}

/// <summary>Updated Nurse or Medical Assistant account details.</summary>
public sealed record UpdateClinicalStaffRequest
{
    [Required, MaxLength(100)]
    public required string FirstName { get; init; }

    [Required, MaxLength(100)]
    public required string LastName { get; init; }

    [Required]
    public required string Role { get; init; }

    [Required, MaxLength(40)]
    public required string IdType { get; init; }

    [Required, MaxLength(100)]
    public required string IdentificationNumber { get; init; }

    [Required, MaxLength(8)]
    public required string CountryCode { get; init; }

    [Required, MaxLength(24)]
    public required string PhoneNumber { get; init; }
}

/// <summary>Identifier used to request a clinical staff sign-in code.</summary>
public sealed record ClinicalStaffOtpRequest
{
    [Required, MaxLength(32)]
    public required string StaffId { get; init; }
}

/// <summary>Masked destination and optional development-only OTP.</summary>
public sealed record ClinicalStaffOtpRequestResponse(string MaskedPhone, string? DevelopmentOtp);

/// <summary>Clinical staff sign-in code verification request.</summary>
public sealed record ClinicalStaffOtpVerifyRequest
{
    [Required, MaxLength(32)]
    public required string StaffId { get; init; }

    [Required, StringLength(6, MinimumLength = 6)]
    public required string Otp { get; init; }
}

/// <summary>Authenticated Nurse or Medical Assistant session.</summary>
public sealed record ClinicalStaffLoginResponse(
    string StaffId,
    string StaffName,
    string Role,
    string SessionToken);

/// <summary>Optional measurements recorded together during a clinic visit.</summary>
public sealed record VitalMeasurementsRequest
{
    [Range(50, 300)]
    public int? SystolicBp { get; init; }

    [Range(30, 200)]
    public int? DiastolicBp { get; init; }

    [Range(1, 300)]
    public int? HeartRate { get; init; }

    [Range(typeof(decimal), "25", "45")]
    public decimal? TemperatureC { get; init; }

    [MaxLength(32)]
    public string? TemperatureSite { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public decimal? Spo2Percent { get; init; }

    [Range(1, 100)]
    public int? RespiratoryRate { get; init; }

    [Range(typeof(decimal), "20", "250")]
    public decimal? HeightCm { get; init; }

    [Range(typeof(decimal), "0.1", "500")]
    public decimal? WeightKg { get; init; }
}

/// <summary>Payload for appending a new clinic vital entry.</summary>
public sealed record CreatePatientVitalRequest
{
    [Required, MaxLength(450)]
    public required string PatientId { get; init; }

    [MaxLength(450)]
    public string? AppointmentId { get; init; }

    [Required]
    public required VitalMeasurementsRequest Measurements { get; init; }

    [MaxLength(2000)]
    public string? Notes { get; init; }
}

/// <summary>Payload for voiding an incorrect entry and appending its correction.</summary>
public sealed record CorrectPatientVitalRequest
{
    [Required, MaxLength(500)]
    public required string Reason { get; init; }

    [Required]
    public required VitalMeasurementsRequest Measurements { get; init; }

    [MaxLength(2000)]
    public string? Notes { get; init; }
}

/// <summary>Vital measurements returned for one timestamped entry.</summary>
public sealed record VitalMeasurementsResponse(
    int? SystolicBp,
    int? DiastolicBp,
    int? HeartRate,
    decimal? TemperatureC,
    string? TemperatureSite,
    decimal? Spo2Percent,
    int? RespiratoryRate,
    decimal? HeightCm,
    decimal? WeightKg,
    decimal? Bmi);

/// <summary>One append-only patient vital entry.</summary>
public sealed record PatientVitalResponse(
    string VitalId,
    string PatientId,
    string? AppointmentId,
    string RecordedBy,
    string RecordedByName,
    string RecordedRole,
    DateTimeOffset RecordedAt,
    VitalMeasurementsResponse Measurements,
    string? Notes,
    string Source,
    bool IsVoided,
    DateTimeOffset? VoidedAt,
    string? VoidedBy,
    string? VoidReason,
    string? CorrectionVitalId);
