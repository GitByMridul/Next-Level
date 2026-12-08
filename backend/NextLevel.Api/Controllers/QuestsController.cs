using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextLevel.Api.Auth;
using NextLevel.Api.Dtos.Completions;
using NextLevel.Api.Dtos.Quests;
using NextLevel.Api.Services;

namespace NextLevel.Api.Controllers;

/// <summary>
/// Thin controller: model validation is automatic ([ApiController]), the services do the work,
/// and the controller only translates results into HTTP status codes.
/// </summary>
[ApiController]
[Authorize]
[Route("api/quests")]
public class QuestsController(QuestService quests, CompletionService completions) : ControllerBase
{
    /// <summary>List quests. Inactive ones are hidden unless includeInactive=true.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<QuestResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuestResponse>>> GetAll([FromQuery] bool includeInactive = false) =>
        Ok(await quests.GetAllAsync(User.GetPlayerId(), includeInactive));

    /// <summary>Active quests with done/not-done status for today (or this week, for weekly quests).</summary>
    [HttpGet("today")]
    [ProducesResponseType<TodayResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TodayResponse>> GetToday()
    {
        var today = await completions.GetTodayAsync(User.GetPlayerId());
        return today is null ? Unauthorized() : Ok(today);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<QuestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestResponse>> GetById(int id)
    {
        var quest = await quests.GetByIdAsync(User.GetPlayerId(), id);
        return quest is null ? NotFound() : Ok(quest);
    }

    [HttpPost]
    [ProducesResponseType<QuestResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<QuestResponse>> Create(CreateQuestRequest request)
    {
        var created = await quests.CreateAsync(User.GetPlayerId(), request);
        // 201 + Location header (/api/quests/{id}): the REST way to say "created, here it is".
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<QuestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestResponse>> Update(int id, UpdateQuestRequest request)
    {
        var updated = await quests.UpdateAsync(User.GetPlayerId(), id, request);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Deactivate (soft delete). History and XP are kept.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id) =>
        await quests.DeactivateAsync(User.GetPlayerId(), id) ? NoContent() : NotFound();

    /// <summary>Bring a deactivated quest back.</summary>
    [HttpPost("{id:int}/reactivate")]
    [ProducesResponseType<QuestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestResponse>> Reactivate(int id)
    {
        var quest = await quests.ReactivateAsync(User.GetPlayerId(), id);
        return quest is null ? NotFound() : Ok(quest);
    }

    /// <summary>
    /// Complete a quest for a local date (default: today in the player's time zone). Idempotent:
    /// 201 the first time, 200 with alreadyCompleted=true on repeats, and XP is only ever awarded once.
    /// </summary>
    [HttpPost("{id:int}/complete")]
    [ProducesResponseType<CompleteQuestResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<CompleteQuestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompleteQuestResponse>> Complete(int id, CompleteQuestRequest? request)
    {
        var result = await completions.CompleteAsync(User.GetPlayerId(), id, request ?? new CompleteQuestRequest());
        switch (result.Status)
        {
            case CompleteStatus.QuestNotFound:
                return NotFound();
            case CompleteStatus.QuestInactive:
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "Quest is inactive.", detail: result.Error);
            case CompleteStatus.InvalidDate:
                ModelState.AddModelError(nameof(CompleteQuestRequest.Date), result.Error!);
                return ValidationProblem(ModelState);
            case CompleteStatus.AlreadyCompleted:
                return Ok(result.Response);
            default:
                return StatusCode(StatusCodes.Status201Created, result.Response);
        }
    }

    /// <summary>Undo a completion (default: today's). Removes the XP it gave.</summary>
    [HttpDelete("{id:int}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Undo(int id, [FromQuery] DateOnly? date) =>
        await completions.UndoAsync(User.GetPlayerId(), id, date) ? NoContent() : NotFound();
}
