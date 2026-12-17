using Microsoft.EntityFrameworkCore;
using O.DND.TA.Database.Models;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.Database.Repositories;

public sealed class EFClinicalStaffRepository(AppDbContext db) : IClinicalStaffRepository
{
    public async Task<IReadOnlyList<ClinicalStaff>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.ClinicalStaff.AsNoTracking()
            .OrderBy(staff => staff.LastName)
            .ThenBy(staff => staff.FirstName)
            .ToListAsync(cancellationToken);

    public Task<ClinicalStaff?> GetByIdAsync(string id, CancellationToken cancellationToken) =>
        db.ClinicalStaff.AsNoTracking()
            .SingleOrDefaultAsync(staff => staff.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(
        string idType,
        string identificationNumber,
        string? exceptStaffId,
        CancellationToken cancellationToken) =>
        db.ClinicalStaff.AnyAsync(
            staff => staff.IdType == idType &&
                staff.IdentificationNumber == identificationNumber &&
                staff.Id != exceptStaffId,
            cancellationToken);

    public async Task AddAsync(ClinicalStaff staff, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(staff.Id))
        {
            var prefix = staff.Role == "LAB_TECHNICIAN" ? "LABT" : "STF";
            staff.Id = $"{prefix}{Guid.NewGuid():N}"[..15].ToUpperInvariant();
        }

        db.ClinicalStaff.Add(staff);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(ClinicalStaff staff, CancellationToken cancellationToken)
    {
        var existing = await db.ClinicalStaff
            .SingleOrDefaultAsync(item => item.Id == staff.Id && item.IsActive, cancellationToken);
        if (existing is null)
        {
            return false;
        }

        existing.FirstName = staff.FirstName;
        existing.LastName = staff.LastName;
        existing.Role = staff.Role;
        existing.IdType = staff.IdType;
        existing.IdentificationNumber = staff.IdentificationNumber;
        existing.CountryCode = staff.CountryCode;
        existing.PhoneNumber = staff.PhoneNumber;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeactivateAsync(string id, CancellationToken cancellationToken)
    {
        var staff = await db.ClinicalStaff
            .SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        if (staff is null)
        {
            return false;
        }

        staff.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
