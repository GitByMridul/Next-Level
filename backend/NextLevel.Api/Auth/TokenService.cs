using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NextLevel.Api.Models;

namespace NextLevel.Api.Auth;

/// <summary>Issues signed JWTs. Stateless, so it is registered as a Singleton.</summary>
public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider time)
{
    public (string Token, DateTime ExpiresAtUtc) CreateToken(Player player)
    {
        var jwt = options.Value;
        var now = time.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(jwt.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                // "sub" (subject) = who the token is about. The API reads the player id from here.
                new Claim(JwtRegisteredClaimNames.Sub, player.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(JwtRegisteredClaimNames.Name, player.DisplayName),
            ]),
            SigningCredentials = new SigningCredentials(CreateKey(jwt), SecurityAlgorithms.HmacSha256),
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }

    public static TokenValidationParameters CreateValidationParameters(JwtOptions jwt) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = CreateKey(jwt),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1),
    };

    private static SymmetricSecurityKey CreateKey(JwtOptions jwt) => new(Encoding.UTF8.GetBytes(jwt.SigningKey));
}
