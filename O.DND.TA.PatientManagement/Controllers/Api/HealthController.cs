using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientManagement.Controllers.Api;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var text = JsonSerializer.Serialize(new { status = "Healthy" });
        return Content(text, "application/json");
    }
}
