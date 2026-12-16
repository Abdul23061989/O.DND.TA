using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("api")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly ILogger<AppointmentsController> _logger;

    public AppointmentsController(IAppointmentRepository appointmentRepository, ILogger<AppointmentsController> logger)
    {
        _appointmentRepository = appointmentRepository;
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
            _logger.LogInformation($"[API_APPOINTMENTS] Fetching appointments for patient: {patientId}");
            
            var appointments = _appointmentRepository.GetAll()
                .Where(a => a.PatientId == patientId && a.Status != "DELETED")
                .OrderBy(a => a.AppointmentDateTime)
                .ToList();

            _logger.LogInformation($"[API_APPOINTMENTS] Found {appointments.Count} appointments for patient: {patientId}");
            return Ok(appointments);
        }
        catch (Exception ex)
        {
            _logger.LogError($"[API_APPOINTMENTS] Error fetching appointments for patient {patientId}: {ex.Message}");
            return StatusCode(500, new { error = "Failed to retrieve appointments" });
        }
    }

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

            _logger.LogInformation($"[API_APPOINTMENTS] Found {appointments.Count} total appointments");
            return Ok(appointments);
        }
        catch (Exception ex)
        {
            _logger.LogError($"[API_APPOINTMENTS] Error fetching appointments: {ex.Message}");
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
                _logger.LogWarning($"[API_APPOINTMENTS] Appointment not found: {id}");
                return NotFound(new { error = "Appointment not found" });
            }

            return Ok(appointment);
        }
        catch (Exception ex)
        {
            _logger.LogError($"[API_APPOINTMENTS] Error fetching appointment {id}: {ex.Message}");
            return StatusCode(500, new { error = "Failed to retrieve appointment" });
        }
    }
}
