using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextLevel.Api.Auth;
using NextLevel.Api.Dtos.Trials;
using NextLevel.Api.Services;

namespace NextLevel.Api.Controllers;

/// <summary>Multi-day ranked challenges: browse, start, claim, drop.</summary>
[ApiController]
[Authorize]
[Route("api/trials")]
public class TrialsController(TrialService trials) : ControllerBase
{
    /// <summary>Running trials (with live progress) and the full library with lock state.</summary>
    [HttpGet]
    [ProducesResponseType<TrialBoardResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TrialBoardResponse>> GetBoard()
    {
        var board = await trials.GetBoardAsync(User.GetPlayerId());
        return board is null ? Unauthorized() : Ok(board);
    }

    /// <summary>Start a trial from the library, today.</summary>
    [HttpPost("{key}/start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(string key) => ToHttp(await trials.StartAsync(User.GetPlayerId(), key));

    /// <summary>Claim the reward of a completed trial. Pays once, however many times it is called.</summary>
    [HttpPost("active/{id:int}/claim")]
    [ProducesResponseType<ClaimTrialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Claim(int id) => ToHttp(await trials.ClaimAsync(User.GetPlayerId(), id));

    /// <summary>Drop a running or failed trial.</summary>
    [HttpDelete("active/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Abandon(int id) =>
        await trials.AbandonAsync(User.GetPlayerId(), id) ? NoContent() : NotFound();

    private IActionResult ToHttp(TrialActionResult result) => result.Status switch
    {
        TrialActionStatus.Ok => result.Claim is null ? NoContent() : Ok(result.Claim),
        TrialActionStatus.NotFound => NotFound(),
        _ => Problem(statusCode: StatusCodes.Status409Conflict, title: "Can't do that yet.", detail: result.Error),
    };
}
