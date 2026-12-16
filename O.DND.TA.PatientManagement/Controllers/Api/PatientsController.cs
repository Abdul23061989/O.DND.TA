using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers.Api;

[ApiController]
[Route("api")]
public class PatientsController : ControllerBase
{
    private readonly O.DND.TA.PatientManagement.Shared.IPatientRepository _repository;

    public PatientsController(O.DND.TA.PatientManagement.Shared.IPatientRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("patients")]
    public ActionResult<IEnumerable<Patient>> GetPatients()
    {
        var patients = _repository.GetAll();
        return Ok(patients);
    }

    [HttpGet("GetPatient/{id}")]
    public ActionResult<Patient> GetPatient(string id)
    {
        var patient = _repository.GetById(id);
        return patient == null ? NotFound() : Ok(patient);
    }

    [HttpPost("PostPatient")]
    public IActionResult PostPatient(Patient patient)
    {
        if (patient == null) return BadRequest();
        if (_repository.Exists(patient)) return Conflict("Patient already exists.");

        _repository.Add(patient);
        return CreatedAtAction(nameof(GetPatient), new { id = patient.Id }, patient);
    }

    [HttpPut("UpdatePatient")]
    public IActionResult UpdatePatient(Patient patient)
    {
        if (patient == null || string.IsNullOrWhiteSpace(patient.Id))
        {
            return BadRequest("Patient data must include an ID.");
        }

        var existing = _repository.GetById(patient.Id);
        if (existing == null)
        {
            return NotFound();
        }

        _repository.Update(patient);
        return NoContent();
    }

    [HttpDelete("DeletePatient/{id}")]
    public IActionResult DeletePatient(string id)
    {
        var existing = _repository.GetById(id);
        if (existing == null)
        {
            return NotFound();
        }

        _repository.Delete(id);
        return NoContent();
    }
}
