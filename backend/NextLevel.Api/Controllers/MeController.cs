using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextLevel.Api.Auth;
using NextLevel.Api.Dtos.Me;
using NextLevel.Api.Services;

namespace NextLevel.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
public class MeController(PlayerService players) : ControllerBase
{
    /// <summary>Level, XP progress, stats and streak for the logged-in player.</summary>
    [HttpGet]
    [ProducesResponseType<PlayerSummaryResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlayerSummaryResponse>> Get()
    {
        var summary = await players.GetSummaryAsync(User.GetPlayerId());
        // A valid token for a player that no longer exists: treat as not logged in.
        return summary is null ? Unauthorized() : Ok(summary);
    }

    /// <summary>Change display name or time zone.</summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(UpdateProfileRequest request)
    {
        var result = await players.UpdateProfileAsync(User.GetPlayerId(), request);
        if (result is null)
        {
            return Unauthorized();
        }

        if (result == false)
        {
            ModelState.AddModelError(nameof(request.TimeZoneId), "Unknown time zone. Use an IANA id like 'Asia/Kolkata'.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }
}
