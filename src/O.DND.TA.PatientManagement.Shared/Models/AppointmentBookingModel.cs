namespace O.DND.TA.PatientManagement.Shared.Models;

public class AppointmentBookingModel
{
    public string PatientId { get; set; } = string.Empty;
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public TimeOnly AppointmentTime { get; set; } = TimeOnly.FromDateTime(DateTime.Now);
    public string TimeZone { get; set; } = "IST";
    public string DoctorName { get; set; } = "Dr. Zubaida Mubeen";
    public string DoctorId { get; set; } = string.Empty;
}
