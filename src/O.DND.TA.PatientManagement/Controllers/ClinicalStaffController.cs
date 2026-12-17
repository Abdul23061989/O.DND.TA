using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public sealed class ClinicalStaffController(
    ClinicalStaffApiClient staffApiClient,
    ILogger<ClinicalStaffController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!IsAdminSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        try
        {
            return View(await staffApiClient.GetAllAsync("NURSE,MEDICAL_ASSISTANT", cancellationToken));
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Unable to load clinical staff accounts.");
            TempData["Error"] = "Unable to load clinical staff accounts. Please try again.";
            return View(Array.Empty<ClinicalStaffResponse>());
        }
    }

    [HttpGet]
    public IActionResult Create()
    {
        return IsAdminSignedIn()
            ? View(new CreateClinicalStaffRequest
            {
                FirstName = string.Empty,
                LastName = string.Empty,
                Role = string.Empty,
                IdType = string.Empty,
                IdentificationNumber = string.Empty,
                CountryCode = string.Empty,
                PhoneNumber = string.Empty
            })
            : RedirectToAction("Index", "Login");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateClinicalStaffRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsAdminSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        if (!ModelState.IsValid)
        {
            return View(request);
        }

        try
        {
            var created = await staffApiClient.CreateAsync(request, cancellationToken);
            TempData["Message"] = $"{created.Role.Replace('_', ' ')} account created. Staff ID: {created.Id}.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to create a clinical staff account.");
            ModelState.AddModelError(string.Empty, exception.StatusCode switch
            {
                HttpStatusCode.Conflict => "A staff member with this government ID already exists.",
                HttpStatusCode.Unauthorized => "Staff account management is not configured for this portal.",
                _ => "Unable to create the account. Check the details and try again."
            });
            return View(request);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        if (!IsAdminSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        try
        {
            var staff = await staffApiClient.GetByIdAsync(id, cancellationToken);
            if (staff is null)
            {
                return NotFound();
            }

            ViewBag.StaffId = staff.Id;
            return View(new UpdateClinicalStaffRequest
            {
                FirstName = staff.FirstName,
                LastName = staff.LastName,
                Role = staff.Role,
                IdType = staff.IdType,
                IdentificationNumber = staff.IdentificationNumber,
                CountryCode = staff.CountryCode,
                PhoneNumber = staff.PhoneNumber
            });
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Unable to load clinical staff account {StaffId} for editing.", id);
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        string id,
        UpdateClinicalStaffRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsAdminSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        ViewBag.StaffId = id;
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        try
        {
            await staffApiClient.UpdateAsync(id, request, cancellationToken);
            TempData["Message"] = "Clinical staff account updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to update clinical staff account {StaffId}.", id);
            if (exception.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            ModelState.AddModelError(string.Empty, exception.StatusCode == HttpStatusCode.Conflict
                ? "A staff member with this government ID already exists."
                : "Unable to update this account. Check the details and try again.");
            return View(request);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        if (!IsAdminSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        try
        {
            await staffApiClient.DeleteAsync(id, cancellationToken);
            TempData["Message"] = "Clinical staff access removed. Existing vital attribution was preserved.";
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to deactivate clinical staff account {StaffId}.", id);
            TempData["Error"] = exception.StatusCode == HttpStatusCode.NotFound
                ? "Clinical staff account was not found."
                : "Unable to remove clinical staff access. Please retry.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        if (!IsAdminSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        try
        {
            var staff = await staffApiClient.GetAllAsync("NURSE,MEDICAL_ASSISTANT", cancellationToken);
            var rows = new List<string> { "Staff ID,First Name,Last Name,Role,Mobile" };
            rows.AddRange(staff.Select(item => string.Join(',',
                Csv(item.Id),
                Csv(item.FirstName),
                Csv(item.LastName),
                Csv(item.Role),
                Csv($"{item.CountryCode} {item.PhoneNumber}"))));
            return File(Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, rows)), "text/csv", "clinical-staff.csv");
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Unable to export clinical staff accounts.");
            TempData["Error"] = "Unable to export clinical staff accounts. Please try again.";
            return RedirectToAction(nameof(Index));
        }
    }

    private bool IsAdminSignedIn() => !string.IsNullOrWhiteSpace(HttpContext.Session.GetString("User"));

    private static string Csv(string? value) =>
        $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
}
