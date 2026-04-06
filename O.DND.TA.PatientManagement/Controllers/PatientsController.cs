using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public class PatientsController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly ILogger<PatientsController> _logger;

    public PatientsController(PatientApiClient apiClient, ILogger<PatientsController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        _logger.LogInformation("[PATIENTS] Patients page accessed");
        var patients = await _apiClient.GetAllAsync();
        return View(patients);
    }

    public async Task<IActionResult> Export()
    {
        _logger.LogInformation("[PATIENTS] Export patients requested");
        var patients = await _apiClient.GetAllAsync();
        var csv = "CUPID,First Name,Last Name,Date of Birth,Age,Gender,ID Type,Identification Number\n";
        foreach (var p in patients)
        {
            csv += $"{p.Id},{p.FirstName},{p.LastName},{p.DateOfBirth:yyyy-MM-dd},{p.Age},{p.Gender},{p.IdType},{p.IdentificationNumber}\n";
        }
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "patients.csv");
    }
}
