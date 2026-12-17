using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using O.DND.TA.PatientManagement.Shared;
using O.DND.TA.PatientManagement.Shared.Models;

namespace O.DND.TA.PatientManagement.Controllers;

public sealed class LabTechniciansController(
    ClinicalStaffApiClient staffApiClient,
    ILogger<LabTechniciansController> logger) : Controller
{
    private const string LabTechnicianRole = "LAB_TECHNICIAN";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!IsAdminSignedIn())
        {
            return RedirectToAction("Index", "Login");
        }

        try
        {
            return View(await staffApiClient.GetAllAsync(LabTechnicianRole, cancellationToken));
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Unable to load Lab Technician accounts.");
            TempData["Error"] = "Unable to load Lab Technician accounts. Please try again.";
            return View(Array.Empty<ClinicalStaffResponse>());
        }
    }

    [HttpGet]
    public IActionResult Create()
    {
        return IsAdminSignedIn()
            ? View(CreateRequest())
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
            var created = await staffApiClient.CreateAsync(
                request with { Role = LabTechnicianRole },
                cancellationToken);
            TempData["Message"] = $"Lab Technician account created. LabTechID: {created.Id}.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to create a Lab Technician account.");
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
            var staff = await GetLabTechnicianAsync(id, cancellationToken);
            if (staff is null)
            {
                return NotFound();
            }

            ViewBag.StaffId = staff.Id;
            return View(new UpdateClinicalStaffRequest
            {
                FirstName = staff.FirstName,
                LastName = staff.LastName,
                Role = LabTechnicianRole,
                IdType = staff.IdType,
                IdentificationNumber = staff.IdentificationNumber,
                CountryCode = staff.CountryCode,
                PhoneNumber = staff.PhoneNumber
            });
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Unable to load Lab Technician account {StaffId} for editing.", id);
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
            if (await GetLabTechnicianAsync(id, cancellationToken) is null)
            {
                return NotFound();
            }

            await staffApiClient.UpdateAsync(
                id,
                request with { Role = LabTechnicianRole },
                cancellationToken);
            TempData["Message"] = "Lab Technician account updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to update Lab Technician account {StaffId}.", id);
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
            if (await GetLabTechnicianAsync(id, cancellationToken) is null)
            {
                TempData["Error"] = "Lab Technician account was not found.";
            }
            else
            {
                await staffApiClient.DeleteAsync(id, cancellationToken);
                TempData["Message"] = "Lab Technician sign-in access removed.";
            }
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Unable to deactivate Lab Technician account {StaffId}.", id);
            TempData["Error"] = "Unable to remove Lab Technician access. Please retry.";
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
            var staff = await staffApiClient.GetAllAsync(LabTechnicianRole, cancellationToken);
            var rows = new List<string> { "LabTechID,First Name,Last Name,Mobile" };
            rows.AddRange(staff.Select(item => string.Join(',',
                Csv(item.Id),
                Csv(item.FirstName),
                Csv(item.LastName),
                Csv($"{item.CountryCode} {item.PhoneNumber}"))));
            return File(
                Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, rows)),
                "text/csv",
                "lab-technicians.csv");
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Unable to export Lab Technician accounts.");
            TempData["Error"] = "Unable to export Lab Technician accounts. Please try again.";
            return RedirectToAction(nameof(Index));
        }
    }

    private async Task<ClinicalStaffResponse?> GetLabTechnicianAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var staff = await staffApiClient.GetByIdAsync(id, cancellationToken);
        return staff?.Role == LabTechnicianRole ? staff : null;
    }

    private bool IsAdminSignedIn() => !string.IsNullOrWhiteSpace(HttpContext.Session.GetString("User"));

    private static CreateClinicalStaffRequest CreateRequest() => new()
    {
        FirstName = string.Empty,
        LastName = string.Empty,
        Role = LabTechnicianRole,
        IdType = string.Empty,
        IdentificationNumber = string.Empty,
        CountryCode = string.Empty,
        PhoneNumber = string.Empty
    };

    private static string Csv(string? value) =>
        $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
}
