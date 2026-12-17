using System.Text.Json.Serialization;

namespace O.DND.TA.PatientManagement.Shared.Models;

public class Doctor
{
    public string Id { get; set; } = string.Empty; // Unique System identifier for doctor
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string IdType { get; set; } = string.Empty; // Passport, Aadhar, PAN
    public string IdentificationNumber { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty; // Doctor Practice License Registration
    public string DoctorType { get; set; } = string.Empty; // Resident, Guest
    public string? ProfileImageUrl { get; set; } // Optional: Doctor profile picture URL

    [JsonIgnore]
    public string FullName => $"Dr. {FirstName} {LastName}";
}
