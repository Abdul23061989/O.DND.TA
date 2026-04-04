using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public class AppointmentsController : Controller
{
    private readonly PatientRepository _patientRepository;
    private readonly AppointmentRepository _appointmentRepository;

    public AppointmentsController(PatientRepository patientRepository, AppointmentRepository appointmentRepository)
    {
        _patientRepository = patientRepository;
        _appointmentRepository = appointmentRepository;
    }

    public IActionResult Index()
    {
        var appointments = _appointmentRepository.GetAll()
            .OrderBy(a => a.AppointmentDateTime)
            .ToList();

        return View(appointments);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Patients = _patientRepository.GetAll().ToList();
        return View(new AppointmentBookingModel());
    }

    [HttpPost]
    public IActionResult Create(AppointmentBookingModel model)
    {
        ViewBag.Patients = _patientRepository.GetAll().ToList();

        if (string.IsNullOrWhiteSpace(model.PatientId))
        {
            ModelState.AddModelError("PatientId", "Please select a patient.");
        }

        if (model.AppointmentDate == default)
        {
            ModelState.AddModelError("AppointmentDate", "Please select a date.");
        }

        if (model.AppointmentTime == default)
        {
            ModelState.AddModelError("AppointmentTime", "Please select a time.");
        }

        if (string.IsNullOrWhiteSpace(model.TimeZone))
        {
            ModelState.AddModelError("TimeZone", "Please select a time zone.");
        }

        var patient = _patientRepository.GetById(model.PatientId);
        if (patient is null)
        {
            ModelState.AddModelError("PatientId", "Selected patient was not found.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var appointmentDateTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);
        var appointment = new Appointment
        {
            PatientId = patient!.Id,
            PatientFirstName = patient.FirstName,
            PatientLastName = patient.LastName,
            AppointmentDateTime = appointmentDateTime,
            TimeZone = model.TimeZone,
            DoctorName = model.DoctorName
        };

        _appointmentRepository.Add(appointment);

        ViewBag.Message = $"Appointment is scheduled for patient {patient.FirstName} {patient.LastName} with doctor Dr.Zubaida Mubeen on {appointment.AppointmentDateTime:yyyy-MM-dd HH:mm} {appointment.TimeZone}";
        ModelState.Clear();
        return View(new AppointmentBookingModel());
    }

    [HttpPost]
    public IActionResult Delete(string id)
    {
        _appointmentRepository.Delete(id);
        TempData["Message"] = "Appointment canceled successfully.";
        return RedirectToAction(nameof(Index));
    }
}
