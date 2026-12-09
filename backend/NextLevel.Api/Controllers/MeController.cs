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

    /// <summary>Sign a 30, 60 or 90-day contract starting today. Power is counted from the first one.</summary>
    [HttpPost("contract")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AcceptContract(AcceptContractRequest request)
    {
        switch (await players.AcceptContractAsync(User.GetPlayerId(), request.Days))
        {
            case ContractStatus.PlayerNotFound:
                return Unauthorized();
            case ContractStatus.InvalidLength:
                ModelState.AddModelError(nameof(request.Days), "Choose 30, 60 or 90 days.");
                return ValidationProblem(ModelState);
            case ContractStatus.StillRunning:
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "Your current contract is still running.");
            default:
                return NoContent();
        }
    }

    /// <summary>Your power and your place among the rivals, by division.</summary>
    [HttpGet("ladder")]
    [ProducesResponseType<LadderResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LadderResponse>> Ladder()
    {
        var ladder = await players.GetLadderAsync(User.GetPlayerId());
        return ladder is null ? Unauthorized() : Ok(ladder);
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
