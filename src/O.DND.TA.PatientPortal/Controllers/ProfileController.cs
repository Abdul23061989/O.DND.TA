using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.PatientPortal.Models;
using System.Globalization;

namespace O.DND.TA.PatientPortal.Controllers;

public class ProfileController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly PatientVitalsApiClient _vitalsApiClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProfileController> _logger;

    public ProfileController(
        PatientApiClient apiClient,
        PatientVitalsApiClient vitalsApiClient,
        IConfiguration configuration,
        ILogger<ProfileController> logger)
    {
        _apiClient = apiClient;
        _vitalsApiClient = vitalsApiClient;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrEmpty(patientId))
        {
            _logger.LogWarning("[PATIENT_PROFILE] Unauthorized access - redirecting to login");
            return RedirectToAction("Index", "Login");
        }

        try
        {
            var patient = await _apiClient.GetByIdAsync(patientId);
            if (patient == null)
            {
                _logger.LogWarning($"[PATIENT_PROFILE] Patient not found: {patientId}");
                return NotFound();
            }

            var profileImageUrl = HttpContext.Session.GetString("ProfileImageUrl") ?? "/images/default-profile.svg";
            ViewBag.ProfileImageUrl = profileImageUrl;
            
            _logger.LogInformation($"[PATIENT_PROFILE] Profile page accessed for patient: {patientId}");
            return View(patient);
        }
        catch (Exception ex)
        {
            _logger.LogError($"[PATIENT_PROFILE] Error loading profile: {ex.Message}");
            return StatusCode(500);
        }
    }

    [HttpGet]
    public IActionResult History()
    {
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrEmpty(patientId))
        {
            return RedirectToAction("Index", "Login");
        }

        _logger.LogInformation($"[PATIENT_PROFILE] History page accessed for patient: {patientId}");
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Vitals(CancellationToken cancellationToken)
    {
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrEmpty(patientId))
        {
            return RedirectToAction("Index", "Login");
        }

        var portalKey = _configuration["PatientPortalVitalsKey"];
        if (string.IsNullOrWhiteSpace(portalKey))
        {
            _logger.LogError("Patient Portal vitals access is not configured.");
            return View(CreateVitalsViewModel([], false, "Vitals are temporarily unavailable. Please try again later."));
        }

        try
        {
            var patient = await _apiClient.GetByIdAsync(patientId, cancellationToken);
            if (patient is null)
            {
                return NotFound();
            }

            var records = await _vitalsApiClient.GetPatientPortalVitalsAsync(
                patientId,
                portalKey,
                cancellationToken);
            return View(CreateVitalsViewModel(records, IsAdult(patient.DateOfBirth)));
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Unable to load vitals for patient {PatientId}.", patientId);
            return View(CreateVitalsViewModel([], false, "Vitals could not be loaded. Please try again later."));
        }
    }

    private static PatientVitalsViewModel CreateVitalsViewModel(
        IEnumerable<PatientVitalResponse> records,
        bool hasAdultReferenceRanges,
        string? errorMessage = null)
    {
        var chronologicalRecords = records
            .Where(record => !record.IsVoided)
            .OrderBy(record => record.RecordedAt)
            .ToList();
        var entries = chronologicalRecords
            .Select((record, index) => new PatientVitalsEntryViewModel(
                record,
                CreateMetrics(chronologicalRecords, index, hasAdultReferenceRanges)))
            .OrderByDescending(entry => entry.Vital.RecordedAt)
            .ToList();
        var latestMetrics = entries
            .SelectMany(entry => entry.Measurements)
            .GroupBy(metric => metric.Name)
            .Select(group => group.First())
            .OrderBy(metric => MetricOrder(metric.Name))
            .ToList();
        var charts = CreateCharts(chronologicalRecords);

        return new PatientVitalsViewModel(
            entries,
            latestMetrics,
            chronologicalRecords.LastOrDefault()?.RecordedAt,
            charts,
            hasAdultReferenceRanges,
            errorMessage);
    }

    private static IReadOnlyList<VitalMetricViewModel> CreateMetrics(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        bool hasAdultReferenceRanges)
    {
        var record = records[index];
        var measurements = record.Measurements;
        var metrics = new List<VitalMetricViewModel>();

        if (measurements.SystolicBp.HasValue && measurements.DiastolicBp.HasValue)
        {
            var classification = ClassifyBloodPressure(records, index, hasAdultReferenceRanges);
            metrics.Add(CreateMetric(
                "Blood pressure",
                $"{measurements.SystolicBp}/{measurements.DiastolicBp}",
                "mmHg",
                record.RecordedAt,
                classification.Status,
                classification.Trend));
        }

        if (measurements.HeartRate.HasValue)
        {
            var classification = ClassifyHeartRate(records, index, hasAdultReferenceRanges);
            metrics.Add(CreateMetric(
                "Heart rate",
                measurements.HeartRate.Value.ToString(CultureInfo.CurrentCulture),
                "bpm",
                record.RecordedAt,
                classification.Status,
                classification.Trend));
        }

        if (measurements.TemperatureC.HasValue)
        {
            var classification = ClassifyTemperature(records, index, hasAdultReferenceRanges);
            var site = string.IsNullOrWhiteSpace(measurements.TemperatureSite)
                ? string.Empty
                : $" ({measurements.TemperatureSite})";
            metrics.Add(CreateMetric(
                "Temperature",
                $"{FormatDecimal(measurements.TemperatureC.Value)}{site}",
                "°C",
                record.RecordedAt,
                classification.Status,
                classification.Trend));
        }

        if (measurements.Spo2Percent.HasValue)
        {
            var classification = ClassifyOxygenSaturation(records, index, hasAdultReferenceRanges);
            metrics.Add(CreateMetric(
                "Oxygen saturation",
                FormatDecimal(measurements.Spo2Percent.Value),
                "%",
                record.RecordedAt,
                classification.Status,
                classification.Trend));
        }

        if (measurements.RespiratoryRate.HasValue)
        {
            var classification = ClassifyRespiratoryRate(records, index, hasAdultReferenceRanges);
            metrics.Add(CreateMetric(
                "Respiratory rate",
                measurements.RespiratoryRate.Value.ToString(CultureInfo.CurrentCulture),
                "breaths/min",
                record.RecordedAt,
                classification.Status,
                classification.Trend));
        }

        if (measurements.WeightKg.HasValue)
        {
            metrics.Add(CreateMetric(
                "Weight",
                FormatDecimal(measurements.WeightKg.Value),
                "kg",
                record.RecordedAt,
                VitalMetricStatus.TrendOnly,
                DescribeTrend(records, index, item => item.Measurements.WeightKg)));
        }

        if (measurements.HeightCm.HasValue)
        {
            metrics.Add(CreateMetric(
                "Height",
                FormatDecimal(measurements.HeightCm.Value),
                "cm",
                record.RecordedAt,
                VitalMetricStatus.TrendOnly,
                "Individual reference varies by age and development."));
        }

        if (measurements.Bmi.HasValue)
        {
            metrics.Add(CreateMetric(
                "BMI",
                FormatDecimal(measurements.Bmi.Value),
                string.Empty,
                record.RecordedAt,
                VitalMetricStatus.TrendOnly,
                DescribeTrend(records, index, item => item.Measurements.Bmi)));
        }

        return metrics;
    }

    private static VitalMetricViewModel CreateMetric(
        string name,
        string value,
        string unit,
        DateTimeOffset recordedAt,
        VitalMetricStatus status,
        string? trend) =>
        new(name, value, unit, recordedAt, status, trend);

    private static (VitalMetricStatus Status, string Trend) ClassifyBloodPressure(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        bool hasAdultReferenceRanges)
    {
        if (!hasAdultReferenceRanges)
        {
            return (VitalMetricStatus.TrendOnly, "Age-specific reference ranges apply.");
        }

        var measurement = records[index].Measurements;
        var systolic = measurement.SystolicBp!.Value;
        var diastolic = measurement.DiastolicBp!.Value;

        if (systolic < 90 || diastolic < 60 || systolic >= 140 || diastolic >= 90)
        {
            return (VitalMetricStatus.OutsideReference, "Outside general adult reference range.");
        }

        if (systolic < 100 || diastolic < 65)
        {
            return (VitalMetricStatus.Watch, "Near the lower reference limit.");
        }

        if (systolic >= 120 || diastolic >= 80)
        {
            return (VitalMetricStatus.Watch, "Near or above the usual adult reference range.");
        }

        if (IsTrending(records, index, item => item.Measurements.SystolicBp, true, 110) ||
            IsTrending(records, index, item => item.Measurements.DiastolicBp, true, 70))
        {
            return (VitalMetricStatus.Watch, "Rising across the last three readings.");
        }

        return (VitalMetricStatus.WithinRange, "Within general adult reference range.");
    }

    private static (VitalMetricStatus Status, string Trend) ClassifyHeartRate(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        bool hasAdultReferenceRanges)
    {
        if (!hasAdultReferenceRanges)
        {
            return (VitalMetricStatus.TrendOnly, "Age-specific reference ranges apply.");
        }

        var value = records[index].Measurements.HeartRate!.Value;
        if (value < 60 || value > 100)
        {
            return (VitalMetricStatus.OutsideReference, "Outside general adult resting reference range.");
        }

        if (value <= 64 || value >= 90)
        {
            return (VitalMetricStatus.Watch, "Near the usual adult resting range limit.");
        }

        if (IsTrending(records, index, item => item.Measurements.HeartRate, true, 85))
        {
            return (VitalMetricStatus.Watch, "Rising across the last three readings.");
        }

        return (VitalMetricStatus.WithinRange, "Within general adult resting reference range.");
    }

    private static (VitalMetricStatus Status, string Trend) ClassifyTemperature(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        bool hasAdultReferenceRanges)
    {
        if (!hasAdultReferenceRanges)
        {
            return (VitalMetricStatus.TrendOnly, "Age-specific reference ranges apply.");
        }

        var value = records[index].Measurements.TemperatureC!.Value;
        if (value < 35 || value >= 38)
        {
            return (VitalMetricStatus.OutsideReference, "Outside general adult reference range.");
        }

        if (value < 36.1m || value >= 37.3m)
        {
            return (VitalMetricStatus.Watch, "Near the usual adult temperature range limit.");
        }

        if (IsTrending(records, index, item => item.Measurements.TemperatureC, true, 37.0m))
        {
            return (VitalMetricStatus.Watch, "Rising across the last three readings.");
        }

        return (VitalMetricStatus.WithinRange, "Within general adult reference range; measurement site can affect results.");
    }

    private static (VitalMetricStatus Status, string Trend) ClassifyOxygenSaturation(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        bool hasAdultReferenceRanges)
    {
        if (!hasAdultReferenceRanges)
        {
            return (VitalMetricStatus.TrendOnly, "Age-specific reference ranges apply.");
        }

        var value = records[index].Measurements.Spo2Percent!.Value;
        if (value < 92)
        {
            return (VitalMetricStatus.OutsideReference, "Below the general adult reference range.");
        }

        if (value < 95)
        {
            return (VitalMetricStatus.Watch, "Near the lower reference limit.");
        }

        if (IsTrending(records, index, item => item.Measurements.Spo2Percent, false, 97))
        {
            return (VitalMetricStatus.Watch, "Falling across the last three readings.");
        }

        return (VitalMetricStatus.WithinRange, "Within general adult reference range.");
    }

    private static (VitalMetricStatus Status, string Trend) ClassifyRespiratoryRate(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        bool hasAdultReferenceRanges)
    {
        if (!hasAdultReferenceRanges)
        {
            return (VitalMetricStatus.TrendOnly, "Age-specific reference ranges apply.");
        }

        var value = records[index].Measurements.RespiratoryRate!.Value;
        if (value < 10 || value > 24)
        {
            return (VitalMetricStatus.OutsideReference, "Outside general adult reference range.");
        }

        if (value < 12 || value >= 19)
        {
            return (VitalMetricStatus.Watch, "Near the usual adult resting range limit.");
        }

        if (IsTrending(records, index, item => item.Measurements.RespiratoryRate, true, 18))
        {
            return (VitalMetricStatus.Watch, "Rising across the last three readings.");
        }

        return (VitalMetricStatus.WithinRange, "Within general adult resting reference range.");
    }

    private static bool IsTrending(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        Func<PatientVitalResponse, decimal?> valueSelector,
        bool rising,
        decimal threshold)
    {
        var recentValues = GetRecentValues(records, index, valueSelector);
        if (recentValues.Count < 3)
        {
            return false;
        }

        var isConsistent = rising
            ? recentValues[0] < recentValues[1] && recentValues[1] < recentValues[2]
            : recentValues[0] > recentValues[1] && recentValues[1] > recentValues[2];
        return isConsistent && (rising
            ? recentValues[2] >= threshold
            : recentValues[2] <= threshold);
    }

    private static string DescribeTrend(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        Func<PatientVitalResponse, decimal?> valueSelector)
    {
        var recentValues = GetRecentValues(records, index, valueSelector);
        if (recentValues.Count < 3)
        {
            return "Trend appears after three readings.";
        }

        if (recentValues[0] < recentValues[1] && recentValues[1] < recentValues[2])
        {
            return "Rising across the last three readings.";
        }

        if (recentValues[0] > recentValues[1] && recentValues[1] > recentValues[2])
        {
            return "Falling across the last three readings.";
        }

        return "No consistent movement across the last three readings.";
    }

    private static List<decimal> GetRecentValues(
        IReadOnlyList<PatientVitalResponse> records,
        int index,
        Func<PatientVitalResponse, decimal?> valueSelector)
    {
        var values = new List<decimal>(3);
        for (var currentIndex = index; currentIndex >= 0 && values.Count < 3; currentIndex--)
        {
            var value = valueSelector(records[currentIndex]);
            if (value.HasValue)
            {
                values.Add(value.Value);
            }
        }

        values.Reverse();
        return values;
    }

    private static IReadOnlyList<VitalTrendChart> CreateCharts(
        IReadOnlyList<PatientVitalResponse> records) =>
        [
            CreateChart("Weight over time", "kg", "Weight", "#0f766e", records, item => item.Measurements.WeightKg),
            new VitalTrendChart(
                "Blood pressure over time",
                "mmHg",
                [
                    CreateSeries("Systolic", "#4f46e5", records, item => item.Measurements.SystolicBp),
                    CreateSeries("Diastolic", "#0891b2", records, item => item.Measurements.DiastolicBp)
                ]),
            CreateChart("Heart rate over time", "bpm", "Heart rate", "#7c3aed", records, item => item.Measurements.HeartRate),
            CreateChart(
                "Temperature over time",
                "°C",
                "Temperature",
                "#ea580c",
                records,
                item => item.Measurements.TemperatureC,
                item => item.Measurements.TemperatureSite),
            CreateChart(
                "Oxygen saturation over time",
                "%",
                "SpO2",
                "#0284c7",
                records,
                item => item.Measurements.Spo2Percent),
            CreateChart(
                "Respiratory rate over time",
                "breaths/min",
                "Respiratory rate",
                "#475569",
                records,
                item => item.Measurements.RespiratoryRate),
            CreateChart("Height over time", "cm", "Height", "#0d9488", records, item => item.Measurements.HeightCm),
            CreateChart("BMI over time", "", "BMI", "#a16207", records, item => item.Measurements.Bmi)
        ];

    private static VitalTrendChart CreateChart(
        string title,
        string unit,
        string seriesLabel,
        string color,
        IReadOnlyList<PatientVitalResponse> records,
        Func<PatientVitalResponse, decimal?> valueSelector,
        Func<PatientVitalResponse, string?>? contextSelector = null) =>
        new(title, unit, [CreateSeries(seriesLabel, color, records, valueSelector, contextSelector)]);

    private static VitalTrendSeries CreateSeries(
        string label,
        string color,
        IReadOnlyList<PatientVitalResponse> records,
        Func<PatientVitalResponse, decimal?> valueSelector,
        Func<PatientVitalResponse, string?>? contextSelector = null) =>
        new(
            label,
            color,
            records
                .Select(record => (Record: record, Value: valueSelector(record)))
                .Where(item => item.Value.HasValue)
                .Select(item => new VitalTrendPoint(
                    item.Record.RecordedAt,
                    item.Value.GetValueOrDefault(),
                    contextSelector?.Invoke(item.Record)))
                .ToList());

    private static bool IsAdult(DateOnly dateOfBirth)
    {
        if (dateOfBirth == default || dateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return false;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - dateOfBirth.Year;
        if (today < dateOfBirth.AddYears(age))
        {
            age--;
        }

        return age >= 18;
    }

    private static int MetricOrder(string name) => name switch
    {
        "Blood pressure" => 0,
        "Heart rate" => 1,
        "Temperature" => 2,
        "Oxygen saturation" => 3,
        "Respiratory rate" => 4,
        "Weight" => 5,
        "Height" => 6,
        "BMI" => 7,
        _ => int.MaxValue
    };

    private static string FormatDecimal(decimal value) =>
        value.ToString("0.##", CultureInfo.CurrentCulture);
}
