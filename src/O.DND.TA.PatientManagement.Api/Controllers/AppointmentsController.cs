using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using O.DND.TA.PatientManagement.Api.Services;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("api")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IPatientVitalRepository _patientVitalRepository;
    private readonly DoctorSessionService _doctorSessions;
    private readonly ILogger<AppointmentsController> _logger;

    public AppointmentsController(
        IAppointmentRepository appointmentRepository,
        IDoctorRepository doctorRepository,
        IPatientRepository patientRepository,
        IPatientVitalRepository patientVitalRepository,
        DoctorSessionService doctorSessions,
        ILogger<AppointmentsController> logger)
    {
        _appointmentRepository = appointmentRepository;
        _doctorRepository = doctorRepository;
        _patientRepository = patientRepository;
        _patientVitalRepository = patientVitalRepository;
        _doctorSessions = doctorSessions;
        _logger = logger;
    }

    /// <summary>
    /// Get all appointments for a specific patient
    /// </summary>
    /// <param name="patientId">Patient CUPID</param>
    /// <returns>List of appointments for the patient</returns>
    [HttpGet("appointments/{patientId}")]
    [ProducesResponseType(typeof(IEnumerable<Appointment>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetPatientAppointments(string patientId)
    {
        try
        {
            _logger.LogInformation("[API_APPOINTMENTS] Fetching patient appointments");
            
            var appointments = _appointmentRepository.GetAll()
                .Where(a => a.PatientId == patientId && a.Status != "DELETED")
                .OrderBy(a => a.AppointmentDateTime)
                .ToList();

            _logger.LogInformation("[API_APPOINTMENTS] Found {AppointmentCount} patient appointments", appointments.Count);
            return Ok(appointments);
        }

        catch (Exception ex)
        {
            _logger.LogError(ex, "[API_APPOINTMENTS] Error fetching patient appointments");
            return StatusCode(500, new { error = "Failed to retrieve appointments" });
        }
    }

    [HttpGet("appointments/doctor/{doctorId}")]
    [ProducesResponseType(typeof(IEnumerable<Appointment>), StatusCodes.Status200OK)]
    public IActionResult GetDoctorAppointments(
        string doctorId,
        [FromHeader(Name = "X-Doctor-Session")] string? sessionToken)
    {
        if (!_doctorSessions.IsValid(sessionToken, doctorId))
        {
            return Unauthorized();
        }

        try
        {
            var doctor = _doctorRepository.GetById(doctorId);
            if (doctor is null)
            {
                return NotFound(new { error = "Doctor not found" });
            }

            return Ok(GetAppointmentsForDoctor(doctor));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[API_APPOINTMENTS] Error fetching appointments for doctor {DoctorId}", doctorId);
            return StatusCode(500, new { error = "Failed to retrieve doctor appointments" });
        }
    }

    [HttpGet("appointments/doctor/{doctorId}/patients/{patientId}")]
    [ProducesResponseType(typeof(DoctorPatientDetails), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDoctorPatientDetails(
        string doctorId,
        string patientId,
        [FromHeader(Name = "X-Doctor-Session")] string? sessionToken,
        CancellationToken cancellationToken)
    {
        if (!_doctorSessions.IsValid(sessionToken, doctorId))
        {
            return Unauthorized();
        }

        try
        {
            var doctor = _doctorRepository.GetById(doctorId);
            if (doctor is null)
            {
                return NotFound();
            }

            var patientAppointments = GetAppointmentsForDoctor(doctor)
                .Where(appointment => appointment.PatientId == patientId)
                .OrderByDescending(appointment => appointment.AppointmentDateTime)
                .ToList();

            if (patientAppointments.Count == 0)
            {
                return NotFound();
            }

            var patient = _patientRepository.GetById(patientId);
            if (patient is null)
            {
                return NotFound();
            }

            var details = new DoctorPatientDetails
            {
                PatientId = patient.Id,
                FirstName = patient.FirstName,
                LastName = patient.LastName,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                CountryCode = patient.CountryCode,
                PhoneNumber = patient.PhoneNumber,
                Email = patient.Email,
                AppointmentHistory = patientAppointments
            };
            var patientVitals = await _patientVitalRepository.GetByPatientIdAsync(patientId, cancellationToken);
            details.Vitals = patientVitals
                .OrderByDescending(vital => vital.RecordedAt)
                .Select(ToVitalResponse)
                .ToList();
            return Ok(details);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[API_APPOINTMENTS] Error fetching patient details for doctor {DoctorId}", doctorId);
            return StatusCode(500, new { error = "Failed to retrieve patient details" });
        }
    }

    private List<Appointment> GetAppointmentsForDoctor(Doctor doctor)
    {
        var normalizedDoctorName = NormalizeDoctorName(doctor.FullName);
        var hasUniqueName = _doctorRepository.GetAll().Count(d =>
            NormalizeDoctorName(d.FullName) == normalizedDoctorName) == 1;

        return _appointmentRepository.GetAll()
            .Where(appointment => appointment.Status != "DELETED" &&
                (appointment.DoctorId == doctor.Id ||
                 (hasUniqueName &&
                  string.IsNullOrWhiteSpace(appointment.DoctorId) &&
                  NormalizeDoctorName(appointment.DoctorName) == normalizedDoctorName)))
            .OrderBy(appointment => appointment.AppointmentDateTime)
            .ToList();
    }

    private static string NormalizeDoctorName(string? name) =>
        string.Concat((name ?? string.Empty)
            .Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant));

    private static PatientVitalResponse ToVitalResponse(PatientVital vital) => new(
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

    /// <summary>
    /// Get all appointments
    /// </summary>
    /// <returns>List of all appointments</returns>
    [HttpGet("appointments")]
    [ProducesResponseType(typeof(IEnumerable<Appointment>), StatusCodes.Status200OK)]
    public IActionResult GetAllAppointments()
    {
        try
        {
            _logger.LogInformation("[API_APPOINTMENTS] Fetching all appointments");
            
            var appointments = _appointmentRepository.GetAll()
                .Where(a => a.Status != "DELETED")
                .OrderBy(a => a.AppointmentDateTime)
                .ToList();

            _logger.LogInformation("[API_APPOINTMENTS] Found {AppointmentCount} total appointments", appointments.Count);
            return Ok(appointments);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[API_APPOINTMENTS] Error fetching appointments");
            return StatusCode(500, new { error = "Failed to retrieve appointments" });
        }
    }

    /// <summary>
    /// Get appointment by ID
    /// </summary>
    /// <param name="id">Appointment ID</param>
    /// <returns>Appointment details</returns>
    [HttpGet("appointment/{id}")]
    [ProducesResponseType(typeof(Appointment), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetAppointmentById(string id)
    {
        try
        {
            var appointment = _appointmentRepository.GetById(id);
            if (appointment == null)
            {
                _logger.LogWarning("[API_APPOINTMENTS] Appointment not found");
                return NotFound(new { error = "Appointment not found" });
            }

            return Ok(appointment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[API_APPOINTMENTS] Error fetching appointment");
            return StatusCode(500, new { error = "Failed to retrieve appointment" });
        }
    }
}
