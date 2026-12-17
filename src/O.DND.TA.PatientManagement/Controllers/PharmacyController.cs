using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientManagement.Controllers
{
    public class PharmacyController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
