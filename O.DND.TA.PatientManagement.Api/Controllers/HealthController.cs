using Microsoft.AspNetCore.Mvc;

namespace O.DND.TA.PatientManagement.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "Healthy" });
}
