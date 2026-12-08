using Microsoft.AspNetCore.Mvc;
using NextLevel.Api.Dtos;

namespace NextLevel.Api.Controllers;

[ApiController]
[Route("api/[controller]")] // [controller] = class name minus "Controller" -> /api/health
public class HealthController : ControllerBase
{
    [HttpGet]
    public ActionResult<HealthResponse> Get() =>
        Ok(new HealthResponse("ok", DateTime.UtcNow));
}
