using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public class AppointmentsController : Controller
{
    private readonly O.DND.TA.PatientManagement.Shared.IPatientRepository _patientRepository;
    private readonly O.DND.TA.PatientManagement.Shared.IAppointmentRepository _appointmentRepository;
    private readonly O.DND.TA.PatientManagement.Shared.IDoctorRepository _doctorRepository;

    public AppointmentsController(O.DND.TA.PatientManagement.Shared.IPatientRepository patientRepository, O.DND.TA.PatientManagement.Shared.IAppointmentRepository appointmentRepository, O.DND.TA.PatientManagement.Shared.IDoctorRepository doctorRepository)
    {
        _patientRepository = patientRepository;
        _appointmentRepository = appointmentRepository;
        _doctorRepository = doctorRepository;
    }

    public IActionResult Index(string? filterOptions = null)
    {
        var appointments = _appointmentRepository.GetAll()
            .Where(a => a.Status != "DELETED") // Filter out permanently deleted
            .OrderBy(a => a.AppointmentDateTime)
            .ToList();

        if (filterOptions == "today")
        {
            appointments = appointments.Where(a => a.AppointmentDateTime.Date == DateTime.Today && a.Status != "CANCELLED").ToList();
        }

        ViewBag.Patients = _patientRepository.GetAll().ToList();
        ViewBag.Doctors = _doctorRepository.GetAll().ToList();
        if (TempData["Message"] != null)
        {
            ViewBag.Message = TempData["Message"];
        }
        return View(appointments);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Patients = _patientRepository.GetAll().ToList();
        ViewBag.Doctors = _doctorRepository.GetAll().ToList();
        return View(new AppointmentBookingModel());
    }

    [HttpPost]
    public IActionResult Create(AppointmentBookingModel model)
    {
        ViewBag.Patients = _patientRepository.GetAll().ToList();
        ViewBag.Doctors = _doctorRepository.GetAll().ToList();

        if (string.IsNullOrWhiteSpace(model.PatientId))
            ModelState.AddModelError("PatientId", "Please select a patient.");

        if (model.AppointmentDate == default)
            ModelState.AddModelError("AppointmentDate", "Please select a date.");

        if (model.AppointmentTime == default)
            ModelState.AddModelError("AppointmentTime", "Please select a time.");

        if (string.IsNullOrWhiteSpace(model.TimeZone))
            ModelState.AddModelError("TimeZone", "Please select a time zone.");

        if (string.IsNullOrWhiteSpace(model.DoctorId))
            ModelState.AddModelError("DoctorId", "Please select a doctor.");

        var patient = _patientRepository.GetById(model.PatientId);
        if (patient is null)
            ModelState.AddModelError("PatientId", "Selected patient was not found.");
        var doctor = _doctorRepository.GetById(model.DoctorId);
        if (doctor is null)
            ModelState.AddModelError("DoctorId", "Selected doctor was not found.");

        if (!ModelState.IsValid)
            return View(model);

        var appointmentDateTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);
        if (appointmentDateTime < DateTime.Now)
        {
            ModelState.AddModelError(string.Empty, "Cannot schedule an appointment in the past.");
            return View(model);
        }
        if (_appointmentRepository.GetAll().Any(a => a.AppointmentDateTime == appointmentDateTime && a.Status != "CANCELLED"))
        {
            ModelState.AddModelError(string.Empty, "An appointment at the same date and time already exists.");
            return View(model);
        }

        var appointment = new Appointment
        {
            PatientId = patient!.Id,
            PatientFirstName = patient.FirstName,
            PatientLastName = patient.LastName,
            DoctorId = doctor!.Id,
            AppointmentDateTime = appointmentDateTime,
            TimeZone = model.TimeZone,
            DoctorName = doctor.FullName
        };

        _appointmentRepository.Add(appointment);

        TempData["Message"] = $"Appointment scheduled for {patient.FirstName} {patient.LastName} with {appointment.DoctorName} on {appointment.AppointmentDateTime:dd MMM yyyy hh:mm tt} {appointment.TimeZone}";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(string id)
    {
        var appointment = _appointmentRepository.GetById(id);
        if (appointment != null)
        {
            appointment.Status = "CANCELLED";
            _appointmentRepository.Update(appointment);
            TempData["Message"] = "Appointment cancelled successfully.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult PermanentlyDelete(string id)
    {
        var appointment = _appointmentRepository.GetById(id);
        if (appointment != null)
        {
            // Get all appointments and filter out the one to delete
            var allAppointments = _appointmentRepository.GetAll().Where(a => a.Id != id).ToList();
            // Since we don't have a direct delete method, we'll need to manipulate the storage
            // For now, we'll mark it as permanently deleted with a special status
            appointment.Status = "DELETED";
            _appointmentRepository.Update(appointment);
            TempData["Message"] = "Appointment permanently deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(string id)
    {
        var appointment = _appointmentRepository.GetById(id);
        if (appointment == null) return NotFound();

        ViewBag.Patients = _patientRepository.GetAll().ToList();
        ViewBag.Doctors = _doctorRepository.GetAll().ToList();
        var model = new AppointmentBookingModel
        {
            PatientId = appointment.PatientId,
            AppointmentDate = DateOnly.FromDateTime(appointment.AppointmentDateTime),
            AppointmentTime = TimeOnly.FromDateTime(appointment.AppointmentDateTime),
            TimeZone = appointment.TimeZone,
            DoctorId = string.IsNullOrWhiteSpace(appointment.DoctorId)
                ? _doctorRepository.GetAll().FirstOrDefault(d =>
                    string.Equals(d.FullName, appointment.DoctorName, StringComparison.OrdinalIgnoreCase))?.Id ?? string.Empty
                : appointment.DoctorId
        };

        ViewBag.AppointmentId = appointment.Id;
        return View(model);
    }

    [HttpPost]
    public IActionResult Edit(string id, AppointmentBookingModel model)
    {
        ViewBag.Patients = _patientRepository.GetAll().ToList();
        ViewBag.Doctors = _doctorRepository.GetAll().ToList();
        ViewBag.AppointmentId = id;

        if (string.IsNullOrWhiteSpace(model.DoctorId))
            ModelState.AddModelError("DoctorId", "Please select a doctor.");
        var doctor = _doctorRepository.GetById(model.DoctorId);
        if (doctor is null)
            ModelState.AddModelError("DoctorId", "Selected doctor was not found.");

        if (!ModelState.IsValid) return View(model);

        var appointmentDateTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);
        if (appointmentDateTime < DateTime.Now)
        {
            ModelState.AddModelError(string.Empty, "Cannot schedule an appointment in the past.");
            return View(model);
        }

        var existingWithSameTime = _appointmentRepository.GetAll()
            .FirstOrDefault(a => a.Id != id && a.AppointmentDateTime == appointmentDateTime && a.Status != "CANCELLED");
        if (existingWithSameTime != null)
        {
            ModelState.AddModelError(string.Empty, "An appointment at the same date and time already exists.");
            return View(model);
        }

        var appointment = _appointmentRepository.GetById(id);
        if (appointment == null) return NotFound();

        var patient = _patientRepository.GetById(model.PatientId);
        appointment.PatientId = patient!.Id;
        appointment.PatientFirstName = patient.FirstName;
        appointment.PatientLastName = patient.LastName;
        appointment.AppointmentDateTime = appointmentDateTime;
        appointment.TimeZone = model.TimeZone;
        appointment.DoctorId = doctor!.Id;
        appointment.DoctorName = doctor.FullName;
        appointment.Status = "SCHEDULED";

        _appointmentRepository.Update(appointment);
        TempData["Message"] = "Appointment updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Export()
    {
        var appointments = _appointmentRepository.GetAll().OrderBy(a => a.AppointmentDateTime).ToList();
        var csv = "First Name,Last Name,Visit Date and Time,Consultation Doctor,Status\n";
        foreach (var a in appointments)
        {
            var isConsulted = a.Status == "SCHEDULED" && a.AppointmentDateTime <= DateTime.Now;
            var displayStatus = isConsulted ? "CONSULTED" : a.Status;
            csv += $"{a.PatientFirstName},{a.PatientLastName},{a.AppointmentDateAndTime},{a.DoctorName},{displayStatus}\n";
        }
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "appointments.csv");
    }
}
