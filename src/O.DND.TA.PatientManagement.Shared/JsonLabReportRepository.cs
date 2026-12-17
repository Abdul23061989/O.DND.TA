using System.Text.Json;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Shared;

public sealed class JsonLabReportRepository : ILabReportRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _metadataFolder;
    private readonly string _contentFolder;

    public JsonLabReportRepository()
    {
        var dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "O.DND.TA",
            "lab-reports");
        _metadataFolder = Path.Combine(dataFolder, "metadata");
        _contentFolder = Path.Combine(dataFolder, "content");
        Directory.CreateDirectory(_metadataFolder);
        Directory.CreateDirectory(_contentFolder);
    }

    public async Task<IReadOnlyList<LabReport>> GetByPatientIdAsync(
        string patientId,
        CancellationToken cancellationToken)
    {
        var reports = new List<LabReport>();
        foreach (var metadataPath in Directory.EnumerateFiles(_metadataFolder, "*.json"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var json = await File.ReadAllTextAsync(metadataPath, cancellationToken);
            var report = JsonSerializer.Deserialize<LabReport>(json, JsonOptions)
                ?? throw new InvalidDataException($"Lab report metadata is empty: {Path.GetFileName(metadataPath)}");
            if (string.Equals(report.PatientId, patientId, StringComparison.OrdinalIgnoreCase))
            {
                reports.Add(report);
            }
        }

        return reports
            .OrderByDescending(report => report.UploadedAt)
            .ToList();
    }

    public async Task<LabReport?> GetByIdAsync(string reportId, CancellationToken cancellationToken)
    {
        var path = GetMetadataPath(reportId);
        if (path is null || !File.Exists(path))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        return JsonSerializer.Deserialize<LabReport>(json, JsonOptions)
            ?? throw new InvalidDataException($"Lab report metadata is empty: {Path.GetFileName(path)}");
    }

    public async Task AddAsync(LabReport report, Stream content, CancellationToken cancellationToken)
    {
        var contentPath = GetContentPath(report.ReportId);
        if (contentPath is null)
        {
            throw new ArgumentException("The report identifier is invalid.", nameof(report));
        }

        var temporaryContentPath = $"{contentPath}.{Guid.NewGuid():N}.tmp";
        var metadataPath = GetMetadataPath(report.ReportId)
            ?? throw new ArgumentException("The report identifier is invalid.", nameof(report));
        var temporaryMetadataPath = $"{metadataPath}.{Guid.NewGuid():N}.tmp";
        var contentFileCreated = false;
        try
        {
            await using (var output = new FileStream(
                temporaryContentPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await content.CopyToAsync(output, cancellationToken);
            }

            File.Move(temporaryContentPath, contentPath, overwrite: false);
            contentFileCreated = true;
            await File.WriteAllTextAsync(
                temporaryMetadataPath,
                JsonSerializer.Serialize(report, JsonOptions),
                cancellationToken);
            File.Move(temporaryMetadataPath, metadataPath, overwrite: false);
        }
        catch
        {
            if (contentFileCreated && File.Exists(contentPath))
            {
                File.Delete(contentPath);
            }

            throw;
        }
        finally
        {
            if (File.Exists(temporaryContentPath))
            {
                File.Delete(temporaryContentPath);
            }

            if (File.Exists(temporaryMetadataPath))
            {
                File.Delete(temporaryMetadataPath);
            }
        }
    }

    public Task<Stream?> OpenContentAsync(string reportId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetContentPath(reportId);
        if (path is null || !File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream content = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult<Stream?>(content);
    }

    private string? GetMetadataPath(string reportId)
    {
        if (!IsValidReportId(reportId))
        {
            return null;
        }

        return Path.Combine(_metadataFolder, $"{reportId}.json");
    }

    private string? GetContentPath(string reportId)
    {
        if (!IsValidReportId(reportId))
        {
            return null;
        }

        return Path.Combine(_contentFolder, $"{reportId}.bin");
    }

    private static bool IsValidReportId(string reportId) =>
        reportId.StartsWith("rep_", StringComparison.OrdinalIgnoreCase) &&
        Guid.TryParseExact(reportId.AsSpan(4), "N", out _);
}
