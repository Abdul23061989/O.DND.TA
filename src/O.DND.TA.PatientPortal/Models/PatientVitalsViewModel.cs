using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientPortal.Models;

public sealed record PatientVitalsViewModel(
    IReadOnlyList<PatientVitalsEntryViewModel> Entries,
    IReadOnlyList<VitalMetricViewModel> LatestMetrics,
    DateTimeOffset? LatestRecordedAt,
    IReadOnlyList<VitalTrendChart> Charts,
    bool HasAdultReferenceRanges,
    string? ErrorMessage);

public sealed record PatientVitalsEntryViewModel(
    PatientVitalResponse Vital,
    IReadOnlyList<VitalMetricViewModel> Measurements);

public sealed record VitalMetricViewModel(
    string Name,
    string Value,
    string Unit,
    DateTimeOffset RecordedAt,
    VitalMetricStatus Status,
    string? Trend)
{
    public string CssClass => Status switch
    {
        VitalMetricStatus.WithinRange => "normal",
        VitalMetricStatus.Watch => "caution",
        VitalMetricStatus.OutsideReference => "abnormal",
        _ => "trend-only"
    };

    public string StatusLabel => Status switch
    {
        VitalMetricStatus.WithinRange => "Within range",
        VitalMetricStatus.Watch => "Watch",
        VitalMetricStatus.OutsideReference => "Outside range",
        _ => "Trend only"
    };
}

public enum VitalMetricStatus
{
    WithinRange,
    Watch,
    OutsideReference,
    TrendOnly
}

public sealed record VitalTrendChart(
    string Title,
    string Unit,
    IReadOnlyList<VitalTrendSeries> Series);

public sealed record VitalTrendSeries(
    string Label,
    string Color,
    IReadOnlyList<VitalTrendPoint> Points);

public sealed record VitalTrendPoint(DateTimeOffset RecordedAt, decimal Value, string? Context = null);
