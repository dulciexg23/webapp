using Microsoft.AspNetCore.Mvc;

namespace VinhKhanhApi.Controllers;

[ApiController]
public class HealthController : ControllerBase
{
    [HttpGet("/api/health")]
    public IActionResult Health() =>
        Ok(new { status = "ok", server = "ASP.NET Core 9", timestamp = DateTime.UtcNow });
}
