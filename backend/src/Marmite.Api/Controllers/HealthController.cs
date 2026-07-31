using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            Status = "Healthy",
            Utc = DateTime.UtcNow
        });
    }
}
