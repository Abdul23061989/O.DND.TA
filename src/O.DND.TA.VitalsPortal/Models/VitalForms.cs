using System.ComponentModel.DataAnnotations;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.VitalsPortal.Models;

public sealed class VitalEntryForm
{
    [Required]
    public string PatientId { get; set; } = string.Empty;

    public string? AppointmentId { get; set; }

    [Range(50, 300)]
    public int? SystolicBp { get; set; }

    [Range(30, 200)]
    public int? DiastolicBp { get; set; }

    [Range(1, 300)]
    public int? HeartRate { get; set; }

    [Range(typeof(decimal), "25", "45")]
    public decimal? TemperatureC { get; set; }

    [MaxLength(32)]
    public string? TemperatureSite { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal? Spo2Percent { get; set; }

    [Range(1, 100)]
    public int? RespiratoryRate { get; set; }

    [Range(typeof(decimal), "20", "250")]
    public decimal? HeightCm { get; set; }

    [Range(typeof(decimal), "0.1", "500")]
    public decimal? WeightKg { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public VitalMeasurementsRequest ToMeasurements() => new()
    {
        SystolicBp = SystolicBp,
        DiastolicBp = DiastolicBp,
        HeartRate = HeartRate,
        TemperatureC = TemperatureC,
        TemperatureSite = TemperatureSite,
        Spo2Percent = Spo2Percent,
        RespiratoryRate = RespiratoryRate,
        HeightCm = HeightCm,
        WeightKg = WeightKg
    };
}

public sealed class VitalCorrectionForm
{
    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    [Range(50, 300)]
    public int? SystolicBp { get; set; }

    [Range(30, 200)]
    public int? DiastolicBp { get; set; }

    [Range(1, 300)]
    public int? HeartRate { get; set; }

    [Range(typeof(decimal), "25", "45")]
    public decimal? TemperatureC { get; set; }

    [MaxLength(32)]
    public string? TemperatureSite { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal? Spo2Percent { get; set; }

    [Range(1, 100)]
    public int? RespiratoryRate { get; set; }

    [Range(typeof(decimal), "20", "250")]
    public decimal? HeightCm { get; set; }

    [Range(typeof(decimal), "0.1", "500")]
    public decimal? WeightKg { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public VitalMeasurementsRequest ToMeasurements() => new()
    {
        SystolicBp = SystolicBp,
        DiastolicBp = DiastolicBp,
        HeartRate = HeartRate,
        TemperatureC = TemperatureC,
        TemperatureSite = TemperatureSite,
        Spo2Percent = Spo2Percent,
        RespiratoryRate = RespiratoryRate,
        HeightCm = HeightCm,
        WeightKg = WeightKg
    };

    public static VitalCorrectionForm From(PatientVitalResponse vital) => new()
    {
        SystolicBp = vital.Measurements.SystolicBp,
        DiastolicBp = vital.Measurements.DiastolicBp,
        HeartRate = vital.Measurements.HeartRate,
        TemperatureC = vital.Measurements.TemperatureC,
        TemperatureSite = vital.Measurements.TemperatureSite,
        Spo2Percent = vital.Measurements.Spo2Percent,
        RespiratoryRate = vital.Measurements.RespiratoryRate,
        HeightCm = vital.Measurements.HeightCm,
        WeightKg = vital.Measurements.WeightKg,
        Notes = vital.Notes
    };
}

public sealed record VitalsIndexViewModel(
    IReadOnlyList<Patient> Patients,
    IReadOnlyList<Appointment> Appointments,
    IReadOnlyList<PatientVitalResponse> Vitals,
    string? SelectedPatientId,
    string? ErrorMessage);
