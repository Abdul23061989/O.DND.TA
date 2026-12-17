using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientPortal.Models;

public sealed record PatientReportsViewModel(
    IReadOnlyList<LabReportResponse> Reports,
    string? ErrorMessage);
