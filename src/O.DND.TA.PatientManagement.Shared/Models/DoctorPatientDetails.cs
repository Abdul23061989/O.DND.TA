namespace O.DND.TA.PatientManagement.Shared.Models;

public sealed class DoctorPatientDetails
{
    public string PatientId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? Age
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (DateOfBirth == default || DateOfBirth > today)
            {
                return null;
            }

            var age = today.Year - DateOfBirth.Year;
            return today < DateOfBirth.AddYears(age) ? age - 1 : age;
        }
    }

    public List<Appointment> AppointmentHistory { get; set; } = [];
    public List<PatientVitalResponse> Vitals { get; set; } = [];
}
