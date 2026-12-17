using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public interface IClinicalStaffRepository
{
    Task<IReadOnlyList<ClinicalStaff>> GetAllAsync(CancellationToken cancellationToken);
    Task<ClinicalStaff?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(
        string idType,
        string identificationNumber,
        string? exceptStaffId,
        CancellationToken cancellationToken);
    Task AddAsync(ClinicalStaff staff, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(ClinicalStaff staff, CancellationToken cancellationToken);
    Task<bool> DeactivateAsync(string id, CancellationToken cancellationToken);
}
