using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextLevel.Api.Auth;
using NextLevel.Api.Dtos.Insights;
using NextLevel.Api.Services.Insights;

namespace NextLevel.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/insights")]
public class InsightsController(InsightsService insights) : ControllerBase
{
    /// <summary>Weekly summary and suggested quests. weekOf = any date in the wanted week (default: this week).</summary>
    [HttpGet("weekly")]
    [ProducesResponseType<WeeklyInsightResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WeeklyInsightResponse>> GetWeekly([FromQuery] DateOnly? weekOf)
    {
        var result = await insights.GetWeeklyAsync(User.GetPlayerId(), weekOf);
        return result is null ? Unauthorized() : Ok(result);
    }
}
