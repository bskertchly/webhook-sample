using Microsoft.AspNetCore.Mvc;

namespace RealtimeWebhooks.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public ActionResult Get()
    {
        return Ok(new { 
            status = "healthy", 
            timestamp = DateTimeOffset.UtcNow,
            service = "Realtime Webhook Service" 
        });
    }
}