using System.Text.Json.Serialization;

namespace O.DND.TA.PatientManagement.Shared.Models;

public class Patient
{
    public string Id { get; set; } = string.Empty; // CPUID
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PassportId { get; set; } = string.Empty;

    [JsonIgnore]
    public int Age => DateTime.Now.Year - DateOfBirth.Year - (DateTime.Now.DayOfYear < DateOfBirth.DayOfYear ? 1 : 0);
}
