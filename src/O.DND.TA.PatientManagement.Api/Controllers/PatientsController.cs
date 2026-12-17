using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using System.Text.Json;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("api")]
public class PatientsController : ControllerBase
{
    private readonly IPatientRepository _repository;

    public PatientsController(IPatientRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("patients")]
    public IActionResult GetPatients() => Content(JsonSerializer.Serialize(_repository.GetAll()), "application/json");

    [HttpGet("GetPatient/{id}")]
    public ActionResult<Patient> GetPatient(string id)
    {
        var patient = _repository.GetById(id);
        return patient is null ? NotFound() : Ok(patient);
    }

    [HttpPost("PostPatient")]
    public IActionResult PostPatient(Patient patient)
    {
        if (patient is null) return BadRequest();
        if (_repository.Exists(patient)) return Conflict("Patient already exists.");

        _repository.Add(patient);
        return CreatedAtAction(nameof(GetPatient), new { id = patient.Id }, patient);
    }

    [HttpPut("UpdatePatient")]
    public IActionResult UpdatePatient(Patient patient)
    {
        if (patient is null || string.IsNullOrWhiteSpace(patient.Id)) return BadRequest();

        var existing = _repository.GetById(patient.Id);
        if (existing is null) return NotFound();

        _repository.Update(patient);
        return NoContent();
    }

    [HttpDelete("DeletePatient/{id}")]
    public IActionResult DeletePatient(string id)
    {
        var existing = _repository.GetById(id);
        if (existing is null) return NotFound();

        _repository.Delete(id);
        return NoContent();
    }
}
