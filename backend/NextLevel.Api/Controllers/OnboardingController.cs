using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextLevel.Api.Auth;
using NextLevel.Api.Dtos.Onboarding;
using NextLevel.Api.Game;
using NextLevel.Api.Services;

namespace NextLevel.Api.Controllers;

/// <summary>The one-time welcome questionnaire that turns a new player's answers into their first quests.</summary>
[ApiController]
[Authorize]
[Route("api/onboarding")]
public class OnboardingController(PlayerService players) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<OnboardingOptionsResponse>(StatusCodes.Status200OK)]
    public ActionResult<OnboardingOptionsResponse> Options() => Ok(new OnboardingOptionsResponse(GoalCatalog.All));

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Complete(OnboardingRequest request)
    {
        switch (await players.CompleteOnboardingAsync(User.GetPlayerId(), request))
        {
            case OnboardingStatus.PlayerNotFound:
                return Unauthorized();
            case OnboardingStatus.UnknownGoal:
                ModelState.AddModelError(nameof(request.Goals), "Unknown goal. Use the keys from GET /api/onboarding.");
                return ValidationProblem(ModelState);
            case OnboardingStatus.AlreadyDone:
                // 409, not 200: running it twice would otherwise wipe quests the player has set up since.
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "Onboarding is already complete.");
            default:
                return NoContent();
        }
    }
}
