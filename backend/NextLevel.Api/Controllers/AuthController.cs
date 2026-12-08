using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NextLevel.Api.Auth;
using NextLevel.Api.Dtos.Auth;
using NextLevel.Api.Services;

namespace NextLevel.Api.Controllers;

/// <summary>Anonymous endpoints that hand out JWTs. Rate limited against password guessing.</summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var result = await auth.RegisterAsync(request);
        switch (result.Status)
        {
            case RegisterStatus.InvalidTimeZone:
                ModelState.AddModelError(nameof(request.TimeZoneId), "Unknown time zone. Use an IANA id like 'Asia/Kolkata'.");
                return ValidationProblem(ModelState);
            case RegisterStatus.EmailTaken:
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "Email already registered.");
            default:
                return Created("/api/me", result.Response);
        }
    }

    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var response = await auth.LoginAsync(request);
        return response is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.")
            : Ok(response);
    }
}
