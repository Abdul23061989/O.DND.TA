using System.Text.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public sealed class JsonClinicalStaffRepository : IClinicalStaffRepository
{
    private static readonly object FileLock = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _filePath;

    public JsonClinicalStaffRepository()
    {
        var dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "O.DND.TA");
        Directory.CreateDirectory(dataFolder);
        _filePath = Path.Combine(dataFolder, "clinical-staff.json");
    }

    public Task<IReadOnlyList<ClinicalStaff>> GetAllAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (FileLock)
        {
            IReadOnlyList<ClinicalStaff> staff = ReadAll()
                .OrderBy(item => item.LastName)
                .ThenBy(item => item.FirstName)
                .ToList();
            return Task.FromResult(staff);
        }
    }

    public Task<ClinicalStaff?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (FileLock)
        {
            return Task.FromResult(ReadAll().SingleOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public Task<bool> ExistsAsync(
        string idType,
        string identificationNumber,
        string? exceptStaffId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (FileLock)
        {
            return Task.FromResult(ReadAll().Any(item =>
                !string.Equals(item.Id, exceptStaffId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(item.IdType, idType, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(item.IdentificationNumber, identificationNumber, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public Task AddAsync(ClinicalStaff staff, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (FileLock)
        {
            var records = ReadAll();
            if (string.IsNullOrWhiteSpace(staff.Id))
            {
                var prefix = staff.Role == "LAB_TECHNICIAN" ? "LABT" : "STF";
                staff.Id = $"{prefix}{Guid.NewGuid():N}"[..15].ToUpperInvariant();
            }

            records.Add(staff);
            WriteAll(records);
        }

        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(ClinicalStaff staff, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (FileLock)
        {
            var records = ReadAll();
            var existing = records.SingleOrDefault(item =>
                string.Equals(item.Id, staff.Id, StringComparison.OrdinalIgnoreCase) && item.IsActive);
            if (existing is null)
            {
                return Task.FromResult(false);
            }

            existing.FirstName = staff.FirstName;
            existing.LastName = staff.LastName;
            existing.Role = staff.Role;
            existing.IdType = staff.IdType;
            existing.IdentificationNumber = staff.IdentificationNumber;
            existing.CountryCode = staff.CountryCode;
            existing.PhoneNumber = staff.PhoneNumber;
            WriteAll(records);
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeactivateAsync(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (FileLock)
        {
            var records = ReadAll();
            var staff = records.SingleOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase) && item.IsActive);
            if (staff is null)
            {
                return Task.FromResult(false);
            }

            staff.IsActive = false;
            WriteAll(records);
            return Task.FromResult(true);
        }
    }

    private List<ClinicalStaff> ReadAll()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        var json = File.ReadAllText(_filePath);
        return JsonSerializer.Deserialize<List<ClinicalStaff>>(json, JsonOptions) ?? [];
    }

    private void WriteAll(List<ClinicalStaff> records)
    {
        var temporaryPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(records, JsonOptions));
        File.Move(temporaryPath, _filePath, true);
    }
}
