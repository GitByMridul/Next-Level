using System.ComponentModel.DataAnnotations;

namespace NextLevel.Api.Auth;

/// <summary>
/// Options pattern: the "Jwt" section of configuration bound to a typed class and validated at startup.
/// SigningKey is a secret: it comes from `dotnet user-secrets` (dev) or the Jwt__SigningKey env var (prod),
/// never from appsettings.json in the repo.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = "NextLevel";

    [Required]
    public string Audience { get; set; } = "NextLevel.Web";

    [Required, MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters. Set it with dotnet user-secrets.")]
    public string SigningKey { get; set; } = string.Empty;

    [Range(5, 60 * 24 * 30)]
    public int ExpiryMinutes { get; set; } = 60 * 24 * 7;
}
