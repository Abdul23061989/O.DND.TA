using Microsoft.EntityFrameworkCore;
using O.DND.TA.Database.Models;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.Database.Repositories;

public sealed class EFPatientVitalRepository(AppDbContext db) : IPatientVitalRepository
{
    public async Task<IReadOnlyList<PatientVital>> GetByPatientIdAsync(
        string patientId,
        CancellationToken cancellationToken) =>
        await db.PatientVitals.AsNoTracking()
            .Where(vital => vital.PatientId == patientId)
            .OrderByDescending(vital => vital.RecordedAt)
            .ToListAsync(cancellationToken);

    public Task<PatientVital?> GetByIdAsync(string vitalId, CancellationToken cancellationToken) =>
        db.PatientVitals.AsNoTracking()
            .SingleOrDefaultAsync(vital => vital.VitalId == vitalId, cancellationToken);

    public async Task AddAsync(PatientVital vital, CancellationToken cancellationToken)
    {
        db.PatientVitals.Add(vital);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddCorrectionAsync(
        PatientVital original,
        PatientVital correction,
        string staffId,
        string reason,
        CancellationToken cancellationToken)
    {
        var originalEntry = db.PatientVitals.Attach(original);
        originalEntry.Property(vital => vital.IsVoided).OriginalValue = false;
        original.IsVoided = true;
        original.VoidedAt = DateTimeOffset.UtcNow;
        original.VoidedBy = staffId;
        original.VoidReason = reason;
        original.CorrectionVitalId = correction.VitalId;

        originalEntry.Property(vital => vital.IsVoided).IsModified = true;
        originalEntry.Property(vital => vital.VoidedAt).IsModified = true;
        originalEntry.Property(vital => vital.VoidedBy).IsModified = true;
        originalEntry.Property(vital => vital.VoidReason).IsModified = true;
        originalEntry.Property(vital => vital.CorrectionVitalId).IsModified = true;
        db.PatientVitals.Add(correction);
        await db.SaveChangesAsync(cancellationToken);
    }
}
