namespace O.DND.TA.PatientManagement.Shared.Models;

public class Appointment
{
    public string Id { get; set; } = string.Empty;
    public string PatientId { get; set; } = string.Empty;
    public string PatientFirstName { get; set; } = string.Empty;
    public string PatientLastName { get; set; } = string.Empty;
    public DateTime AppointmentDateTime { get; set; }
    public string TimeZone { get; set; } = "IST";
    public string DoctorName { get; set; } = "Dr. Zubaida Mubeen";

    public string AppointmentDateAndTime => $"{AppointmentDateTime:yyyy-MM-dd HH:mm} {TimeZone}";
    public string Status { get; set; } = "SCHEDULED";
}
