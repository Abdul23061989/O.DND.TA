namespace O.DND.TA.PatientManagement.Shared.Models;

public sealed class PatientVital
{
    public string VitalId { get; set; } = string.Empty;
    public string PatientId { get; set; } = string.Empty;
    public string? AppointmentId { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public string RecordedByName { get; set; } = string.Empty;
    public string RecordedRole { get; set; } = string.Empty;
    public DateTimeOffset RecordedAt { get; set; }
    public int? SystolicBp { get; set; }
    public int? DiastolicBp { get; set; }
    public int? HeartRate { get; set; }
    public decimal? TemperatureC { get; set; }
    public string? TemperatureSite { get; set; }
    public decimal? Spo2Percent { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal? Bmi { get; set; }
    public string? Notes { get; set; }
    public string Source { get; set; } = "CLINIC";
    public bool IsVoided { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
    public string? CorrectionVitalId { get; set; }
}
