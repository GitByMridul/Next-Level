using System.ComponentModel.DataAnnotations;

namespace NextLevel.Api.Dtos.Auth;

public record RegisterRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;

    [Required, StringLength(40, MinimumLength = 2)]
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>IANA id like "Asia/Kolkata". Defaults to Asia/Kolkata.</summary>
    [StringLength(64)]
    public string? TimeZoneId { get; init; }
}

public record LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

/// <param name="Onboarded">False until the welcome questionnaire is done; the client routes to it.</param>
public record AuthResponse(string Token, DateTime ExpiresAtUtc, string DisplayName, bool Onboarded);
