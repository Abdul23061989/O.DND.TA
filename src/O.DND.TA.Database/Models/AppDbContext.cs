using Microsoft.EntityFrameworkCore;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.Database.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Patient> Patients { get; set; } = null!;
    public DbSet<Doctor> Doctors { get; set; } = null!;
    public DbSet<Appointment> Appointments { get; set; } = null!;
    public DbSet<ClinicalStaff> ClinicalStaff { get; set; } = null!;
    public DbSet<PatientVital> PatientVitals { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClinicalStaff>(entity =>
        {
            entity.ToTable("clinical_staff");
            entity.HasKey(staff => staff.Id);
            entity.Property(staff => staff.Id).HasMaxLength(32);
            entity.Property(staff => staff.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(staff => staff.LastName).HasMaxLength(100).IsRequired();
            entity.Property(staff => staff.Role).HasMaxLength(32).IsRequired();
            entity.Property(staff => staff.IdType).HasMaxLength(40).IsRequired();
            entity.Property(staff => staff.IdentificationNumber).HasMaxLength(100).IsRequired();
            entity.Property(staff => staff.CountryCode).HasMaxLength(8).IsRequired();
            entity.Property(staff => staff.PhoneNumber).HasMaxLength(24).IsRequired();
            entity.HasIndex(staff => new { staff.IdType, staff.IdentificationNumber }).IsUnique();
        });

        modelBuilder.Entity<PatientVital>(entity =>
        {
            entity.ToTable("patient_vitals");
            entity.HasKey(vital => vital.VitalId);
            entity.Property(vital => vital.VitalId).HasMaxLength(64).HasColumnName("vital_id");
            entity.Property(vital => vital.PatientId).HasMaxLength(450).HasColumnName("patient_id").IsRequired();
            entity.Property(vital => vital.AppointmentId).HasMaxLength(450).HasColumnName("appointment_id");
            entity.Property(vital => vital.RecordedBy).HasMaxLength(32).HasColumnName("recorded_by").IsRequired();
            entity.Property(vital => vital.RecordedByName).HasMaxLength(201).HasColumnName("recorded_by_name").IsRequired();
            entity.Property(vital => vital.RecordedRole).HasMaxLength(32).HasColumnName("recorded_role").IsRequired();
            entity.Property(vital => vital.RecordedAt).HasColumnName("recorded_at").IsRequired();
            entity.Property(vital => vital.SystolicBp).HasColumnName("systolic_bp");
            entity.Property(vital => vital.DiastolicBp).HasColumnName("diastolic_bp");
            entity.Property(vital => vital.HeartRate).HasColumnName("heart_rate");
            entity.Property(vital => vital.TemperatureC).HasPrecision(4, 1).HasColumnName("temperature_c");
            entity.Property(vital => vital.TemperatureSite).HasMaxLength(32).HasColumnName("temperature_site");
            entity.Property(vital => vital.Spo2Percent).HasPrecision(5, 2).HasColumnName("spo2_percent");
            entity.Property(vital => vital.RespiratoryRate).HasColumnName("respiratory_rate");
            entity.Property(vital => vital.HeightCm).HasPrecision(6, 2).HasColumnName("height_cm");
            entity.Property(vital => vital.WeightKg).HasPrecision(6, 2).HasColumnName("weight_kg");
            entity.Property(vital => vital.Bmi).HasPrecision(5, 2).HasColumnName("bmi");
            entity.Property(vital => vital.Notes).HasMaxLength(2000).HasColumnName("notes");
            entity.Property(vital => vital.Source).HasMaxLength(32).HasColumnName("source").IsRequired();
            entity.Property(vital => vital.IsVoided).HasColumnName("is_voided").IsConcurrencyToken();
            entity.Property(vital => vital.VoidedAt).HasColumnName("voided_at");
            entity.Property(vital => vital.VoidedBy).HasMaxLength(32).HasColumnName("voided_by");
            entity.Property(vital => vital.VoidReason).HasMaxLength(500).HasColumnName("void_reason");
            entity.Property(vital => vital.CorrectionVitalId).HasMaxLength(64).HasColumnName("correction_vital_id");
            entity.HasIndex(vital => new { vital.PatientId, vital.RecordedAt });
            entity.HasIndex(vital => vital.AppointmentId);
        });
    }
}
