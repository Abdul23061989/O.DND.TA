using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientManagement.Controllers
{
    public class ReportsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
