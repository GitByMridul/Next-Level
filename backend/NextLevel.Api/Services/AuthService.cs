using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Auth;
using NextLevel.Api.Data;
using NextLevel.Api.Dtos.Auth;
using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Services;

public enum RegisterStatus { Created, EmailTaken, InvalidTimeZone }

public record RegisterResult(RegisterStatus Status, AuthResponse? Response = null);

/// <summary>Registration and login. Passwords are hashed with ASP.NET Core Identity's PasswordHasher (PBKDF2, salted).</summary>
public class AuthService(
    AppDbContext db,
    IPasswordHasher<Player> hasher,
    TokenService tokens,
    TimeProvider time,
    ILogger<AuthService> logger)
{
    public async Task<RegisterResult> RegisterAsync(RegisterRequest request)
    {
        var email = NormalizeEmail(request.Email);
        var timeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId) ? PlayerClock.DefaultTimeZoneId : request.TimeZoneId.Trim();

        if (!PlayerClock.IsValidTimeZone(timeZoneId))
        {
            return new RegisterResult(RegisterStatus.InvalidTimeZone);
        }

        if (await db.Players.AnyAsync(p => p.Email == email))
        {
            return new RegisterResult(RegisterStatus.EmailTaken);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var player = new Player
        {
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            TimeZoneId = timeZoneId,
            CreatedAtUtc = now,
        };
        player.PasswordHash = hasher.HashPassword(player, request.Password);
        player.Quests.AddRange(StarterQuests(now));

        db.Players.Add(player);
        await db.SaveChangesAsync();
        logger.LogInformation("Player {PlayerId} registered", player.Id);

        return new RegisterResult(RegisterStatus.Created, CreateAuthResponse(player));
    }

    /// <summary>Returns null for a wrong email OR a wrong password (never say which: that leaks who has an account).</summary>
    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var email = NormalizeEmail(request.Email);
        var player = await db.Players.FirstOrDefaultAsync(p => p.Email == email);
        if (player is null)
        {
            return null;
        }

        var result = hasher.VerifyHashedPassword(player, player.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            player.PasswordHash = hasher.HashPassword(player, request.Password);
            await db.SaveChangesAsync();
        }

        return CreateAuthResponse(player);
    }

    private AuthResponse CreateAuthResponse(Player player)
    {
        var (token, expires) = tokens.CreateToken(player);
        return new AuthResponse(token, expires, player.DisplayName, player.OnboardedAtUtc is not null);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>One quest per category so a new player's dashboard is never empty.</summary>
    private static IEnumerable<Quest> StarterQuests(DateTime now) =>
    [
        new() { Title = "30-minute workout", Category = QuestCategory.Body, XpReward = 40, Frequency = QuestFrequency.Daily, CreatedAtUtc = now },
        new() { Title = "Study block (45 min)", Category = QuestCategory.Mind, XpReward = 40, Frequency = QuestFrequency.Daily, CreatedAtUtc = now },
        new() { Title = "Send 2 job applications", Category = QuestCategory.Career, XpReward = 40, Frequency = QuestFrequency.Daily, DailyTarget = 2, CreatedAtUtc = now },
        new() { Title = "In bed by 23:30", Category = QuestCategory.Discipline, XpReward = 25, Frequency = QuestFrequency.Daily, CreatedAtUtc = now },
    ];
}
