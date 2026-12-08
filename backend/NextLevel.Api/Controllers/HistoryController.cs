using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextLevel.Api.Auth;
using NextLevel.Api.Dtos.Completions;
using NextLevel.Api.Dtos.History;
using NextLevel.Api.Services;

namespace NextLevel.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/history")]
public class HistoryController(HistoryService history) : ControllerBase
{
    /// <summary>
    /// Paged completion log. Example: /api/history?skip=0&amp;take=20&amp;sort=DateDesc&amp;category=Mind&amp;from=2026-12-01
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<CompletionResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<CompletionResponse>>> Get([FromQuery] HistoryQuery query) =>
        Ok(await history.GetAsync(User.GetPlayerId(), query));
}
