namespace O.DND.TA.PatientManagement.Shared.Models;

public class Appointment
{
    public string Id { get; set; } = string.Empty;
    public string PatientId { get; set; } = string.Empty;
    public string PatientFirstName { get; set; } = string.Empty;
    public string PatientLastName { get; set; } = string.Empty;
    public string DoctorId { get; set; } = string.Empty;
    public DateTime AppointmentDateTime { get; set; }
    public string TimeZone { get; set; } = "IST";
    public string DoctorName { get; set; } = "Dr. Zubaida Mubeen";

    // Use 12-hour format with AM/PM for display (e.g. 2026-04-09 03:30 PM IST)
    public string AppointmentDateAndTime => $"{AppointmentDateTime:yyyy-MM-dd hh:mm tt} {TimeZone}";
    public string Status { get; set; } = "SCHEDULED";
}
