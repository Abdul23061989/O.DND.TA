using System.ComponentModel.DataAnnotations;

namespace O.DND.TA.PatientManagement.Shared.Models;

public sealed class DoctorOtpRequest
{
    [Required]
    public string Identifier { get; set; } = string.Empty;
}

public sealed class DoctorOtpVerifyRequest
{
    [Required]
    public string Identifier { get; set; } = string.Empty;

    [Required]
    public string Otp { get; set; } = string.Empty;
}

public sealed record DoctorOtpRequestResponse(string MaskedPhone, string? DevelopmentOtp);

public sealed record DoctorLoginResponse(string DoctorId, string DoctorName, string SessionToken);
