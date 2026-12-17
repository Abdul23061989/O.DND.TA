using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O.DND.TA.PatientManagement.Api.Services;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("api/vitals")]
public sealed class PatientVitalsController(
    IPatientVitalRepository vitals,
    IPatientRepository patients,
    IAppointmentRepository appointments,
    ClinicalStaffSessionService sessions,
    IConfiguration configuration,
    ILogger<PatientVitalsController> logger) : ControllerBase
{
    /// <summary>Gets a patient's vital history for the authenticated Patient Portal session.</summary>
    [HttpGet("patient-portal/{patientId}")]
    [ProducesResponseType(typeof(IReadOnlyList<PatientVitalResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientPortalVitals(
        string patientId,
        [FromHeader(Name = "X-Patient-Portal-Key")] string? portalKey,
        CancellationToken cancellationToken)
    {
        if (!IsValidPatientPortalKey(portalKey))
        {
            return Unauthorized();
        }

        if (patients.GetById(patientId) is null)
        {
            return NotFound(new { message = "Patient was not found." });
        }

        var records = await vitals.GetByPatientIdAsync(patientId, cancellationToken);
        return Ok(records.Select(ToResponse).ToList());
    }

    /// <summary>Gets a patient's timestamped vital history for authenticated clinical staff.</summary>
    [HttpGet("patient/{patientId}")]
    [ProducesResponseType(typeof(IReadOnlyList<PatientVitalResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientVitals(
        string patientId,
        [FromHeader(Name = "X-Vitals-Session")] string? sessionToken,
        CancellationToken cancellationToken)
    {
        if (!IsClinicalSession(sessionToken))
        {
            return Unauthorized();
        }

        if (patients.GetById(patientId) is null)
        {
            return NotFound(new { message = "Patient was not found." });
        }

        var records = await vitals.GetByPatientIdAsync(patientId, cancellationToken);
        return Ok(records.Select(ToResponse).ToList());
    }

    /// <summary>Gets one vital entry for an authenticated clinical staff session.</summary>
    [HttpGet("{vitalId}")]
    [ProducesResponseType(typeof(PatientVitalResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        string vitalId,
        [FromHeader(Name = "X-Vitals-Session")] string? sessionToken,
        CancellationToken cancellationToken)
    {
        if (!IsClinicalSession(sessionToken))
        {
            return Unauthorized();
        }

        var vital = await vitals.GetByIdAsync(vitalId, cancellationToken);
        return vital is null ? NotFound() : Ok(ToResponse(vital));
    }

    /// <summary>Appends a new clinic vital entry without changing existing measurements.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PatientVitalResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(
        [FromBody] CreatePatientVitalRequest request,
        [FromHeader(Name = "X-Vitals-Session")] string? sessionToken,
        CancellationToken cancellationToken)
    {
        var session = GetClinicalSession(sessionToken);
        if (session is null)
        {
            return Unauthorized();
        }

        if (patients.GetById(request.PatientId) is null)
        {
            return NotFound(new { message = "Patient was not found." });
        }

        if (!ValidateMeasurements(request.Measurements, out var validationMessage))
        {
            return BadRequest(new { message = validationMessage });
        }

        if (!string.IsNullOrWhiteSpace(request.AppointmentId))
        {
            var appointment = appointments.GetById(request.AppointmentId);
            if (appointment is null || appointment.PatientId != request.PatientId)
            {
                return BadRequest(new { message = "Appointment does not belong to the selected patient." });
            }
        }

        var vital = CreateVital(
            request.PatientId,
            request.AppointmentId,
            session,
            request.Measurements,
            request.Notes);

        await vitals.AddAsync(vital, cancellationToken);
        var response = ToResponse(vital);
        return CreatedAtAction(nameof(GetPatientVitals), new { patientId = vital.PatientId }, response);
    }

    /// <summary>Voids an incorrect entry and appends a linked corrected measurement entry.</summary>
    [HttpPost("{vitalId}/corrections")]
    [ProducesResponseType(typeof(PatientVitalResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Correct(
        string vitalId,
        [FromBody] CorrectPatientVitalRequest request,
        [FromHeader(Name = "X-Vitals-Session")] string? sessionToken,
        CancellationToken cancellationToken)
    {
        var session = GetClinicalSession(sessionToken);
        if (session is null)
        {
            return Unauthorized();
        }

        var original = await vitals.GetByIdAsync(vitalId, cancellationToken);
        if (original is null)
        {
            return NotFound(new { message = "Vital entry was not found." });
        }

        if (original.IsVoided)
        {
            return Conflict(new { message = "This vital entry has already been corrected." });
        }

        if (!ValidateMeasurements(request.Measurements, out var validationMessage))
        {
            return BadRequest(new { message = validationMessage });
        }

        var correction = CreateVital(
            original.PatientId,
            original.AppointmentId,
            session,
            request.Measurements,
            request.Notes);

        try
        {
            await vitals.AddCorrectionAsync(
                original,
                correction,
                session.StaffId,
                request.Reason.Trim(),
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogWarning(exception, "Concurrent correction attempt for vital {VitalId}", vitalId);
            return Conflict(new { message = "This vital entry was corrected by another staff member." });
        }

        return CreatedAtAction(
            nameof(GetPatientVitals),
            new { patientId = correction.PatientId },
            ToResponse(correction));
    }

    private ClinicalStaffSession? GetClinicalSession(string? sessionToken)
    {
        var session = sessions.Find(sessionToken);
        return session is not null &&
            (session.Role == "NURSE" || session.Role == "MEDICAL_ASSISTANT")
            ? session
            : null;
    }

    private bool IsClinicalSession(string? sessionToken) => GetClinicalSession(sessionToken) is not null;

    private bool IsValidPatientPortalKey(string? suppliedKey)
    {
        var configuredKey = configuration["PatientPortalVitalsKey"];
        if (string.IsNullOrEmpty(configuredKey) || string.IsNullOrEmpty(suppliedKey))
        {
            return false;
        }

        var configuredBytes = Encoding.UTF8.GetBytes(configuredKey);
        var suppliedBytes = Encoding.UTF8.GetBytes(suppliedKey);
        return configuredBytes.Length == suppliedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(configuredBytes, suppliedBytes);
    }

    private static bool ValidateMeasurements(
        VitalMeasurementsRequest measurements,
        out string message)
    {
        if (measurements.SystolicBp.HasValue != measurements.DiastolicBp.HasValue)
        {
            message = "Systolic and diastolic blood pressure must be recorded together.";
            return false;
        }

        message = string.Empty;
        return true;
    }

    private static PatientVital CreateVital(
        string patientId,
        string? appointmentId,
        ClinicalStaffSession session,
        VitalMeasurementsRequest measurements,
        string? notes)
    {
        var heightMeters = measurements.HeightCm / 100m;
        var bmi = heightMeters > 0 && measurements.WeightKg > 0
            ? Math.Round(
                measurements.WeightKg!.Value / (heightMeters.Value * heightMeters.Value),
                2,
                MidpointRounding.AwayFromZero)
            : (decimal?)null;

        return new PatientVital
        {
            VitalId = $"vit_{Guid.NewGuid():N}",
            PatientId = patientId,
            AppointmentId = string.IsNullOrWhiteSpace(appointmentId) ? null : appointmentId,
            RecordedBy = session.StaffId,
            RecordedByName = session.StaffName,
            RecordedRole = session.Role,
            RecordedAt = DateTimeOffset.UtcNow,
            SystolicBp = measurements.SystolicBp,
            DiastolicBp = measurements.DiastolicBp,
            HeartRate = measurements.HeartRate,
            TemperatureC = measurements.TemperatureC,
            TemperatureSite = string.IsNullOrWhiteSpace(measurements.TemperatureSite)
                ? null
                : measurements.TemperatureSite.Trim(),
            Spo2Percent = measurements.Spo2Percent,
            RespiratoryRate = measurements.RespiratoryRate,
            HeightCm = measurements.HeightCm,
            WeightKg = measurements.WeightKg,
            Bmi = bmi,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            Source = "CLINIC"
        };
    }

    private static PatientVitalResponse ToResponse(PatientVital vital) => new(
        vital.VitalId,
        vital.PatientId,
        vital.AppointmentId,
        vital.RecordedBy,
        vital.RecordedByName,
        vital.RecordedRole,
        vital.RecordedAt,
        new VitalMeasurementsResponse(
            vital.SystolicBp,
            vital.DiastolicBp,
            vital.HeartRate,
            vital.TemperatureC,
            vital.TemperatureSite,
            vital.Spo2Percent,
            vital.RespiratoryRate,
            vital.HeightCm,
            vital.WeightKg,
            vital.Bmi),
        vital.Notes,
        vital.Source,
        vital.IsVoided,
        vital.VoidedAt,
        vital.VoidedBy,
        vital.VoidReason,
        vital.CorrectionVitalId);
}
