using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;
using System.Text.Json;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("api")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorRepository _repository;

    public DoctorsController(IDoctorRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("doctors")]
    public IActionResult GetDoctors() => Content(JsonSerializer.Serialize(_repository.GetAll()), "application/json");

    [HttpGet("GetDoctor/{id}")]
    public ActionResult<Doctor> GetDoctor(string id)
    {
        var doctor = _repository.GetById(id);
        return doctor is null ? NotFound() : Ok(doctor);
    }

    [HttpPost("PostDoctor")]
    public IActionResult PostDoctor(Doctor doctor)
    {
        if (doctor is null) return BadRequest();
        if (_repository.Exists(doctor)) return Conflict("Doctor already exists.");

        _repository.Add(doctor);
        return CreatedAtAction(nameof(GetDoctor), new { id = doctor.Id }, doctor);
    }

    [HttpPut("UpdateDoctor")]
    public IActionResult UpdateDoctor(Doctor doctor)
    {
        if (doctor is null || string.IsNullOrWhiteSpace(doctor.Id)) return BadRequest();

        var existing = _repository.GetById(doctor.Id);
        if (existing is null) return NotFound();

        _repository.Update(doctor);
        return NoContent();
    }

    [HttpDelete("DeleteDoctor/{id}")]
    public IActionResult DeleteDoctor(string id)
    {
        var existing = _repository.GetById(id);
        if (existing is null) return NotFound();

        _repository.Delete(id);
        return NoContent();
    }
}
