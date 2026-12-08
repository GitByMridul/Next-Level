using System.Globalization;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace NextLevel.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The logged-in player's id, from the token's "sub" claim. Every query filters by this id:
    /// that filter is what keeps one player's data invisible to another (authorization by ownership).
    /// </summary>
    public static int GetPlayerId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("Authenticated user has no 'sub' claim.");
        return int.Parse(value, CultureInfo.InvariantCulture);
    }
}
