using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientPortal.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        var patientId = HttpContext.Session.GetString("PatientId");
        if (string.IsNullOrEmpty(patientId))
        {
            return RedirectToAction("Index", "Login");
        }
        return RedirectToAction("Index", "Profile");
    }
}
