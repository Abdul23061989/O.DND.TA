using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientManagement.Controllers;

public class BillingController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
