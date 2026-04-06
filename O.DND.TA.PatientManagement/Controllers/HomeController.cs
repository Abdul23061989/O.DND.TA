using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public class HomeController : Controller
{
    private readonly PatientApiClient _apiClient;
    private readonly AppointmentRepository _appointmentRepository;
    private readonly ILogger<HomeController> _logger;

    public HomeController(PatientApiClient apiClient, AppointmentRepository appointmentRepository, ILogger<HomeController> logger)
    {
        _apiClient = apiClient;
        _appointmentRepository = appointmentRepository;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var user = HttpContext.Session.GetString("User");
        _logger.LogInformation($"[HOME] Home page accessed by user: {user}");

        if (user == null)
        {
            _logger.LogWarning("[HOME] Unauthorized access attempt, redirecting to login");
            return RedirectToAction("Index", "Login");
        }

        var patients = await _apiClient.GetAllAsync();
        var appointments = _appointmentRepository.GetAll();
        ViewBag.TotalAppointments = appointments.Count();
        ViewBag.AppointmentsToday = appointments.Count(a => a.AppointmentDateTime.Date == DateTime.Today && a.Status != "CANCELLED");
        ViewBag.TotalAppointments = appointments.Count();
        ViewBag.Patients = patients;

        return View(patients);
    }

    public IActionResult About()
    {
        return View();
    }

    public IActionResult Contact()
    {
        return View();
    }

    public IActionResult Error()
    {
        return View();
    }
}
