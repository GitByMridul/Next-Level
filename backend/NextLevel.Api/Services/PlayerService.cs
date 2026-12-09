using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Data;
using NextLevel.Api.Dtos.Me;
using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Services;

/// <summary>Builds the player summary: level, stats and streak are all derived here, never stored.</summary>
public class PlayerService(AppDbContext db, TimeProvider time)
{
    public async Task<PlayerSummaryResponse?> GetSummaryAsync(int playerId)
    {
        var player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return null;
        }

        var today = PlayerClock.LocalToday(time, player.TimeZoneId);

        // GROUP BY in SQL: the database sums XP per category, we only receive 4 small rows.
        var xpByCategory = await db.QuestCompletions.AsNoTracking()
            .Where(c => c.PlayerId == playerId)
            .GroupBy(c => c.Quest!.Category)
            .Select(g => new { Category = g.Key, Xp = g.Sum(c => c.XpAwarded) })
            .ToDictionaryAsync(x => x.Category, x => x.Xp);

        var stats = Enum.GetValues<QuestCategory>()
            .Select(category =>
            {
                var xp = xpByCategory.GetValueOrDefault(category);
                return new StatResponse(category, Stats.NameFor(category), xp, LevelCalculator.FromTotalXp(xp).Level);
            })
            .ToList();

        var streak = StreakCalculator.Calculate(await db.GetDailyCompletionDatesAsync(playerId), today);
        var level = LevelCalculator.FromTotalXp(player.TotalXp);
        var rank = Ranks.ForLevel(level.Level);
        var nextRank = Ranks.Next(rank);

        return new PlayerSummaryResponse(
            player.DisplayName,
            player.Email,
            player.TimeZoneId,
            today,
            player.TotalXp,
            level.Level,
            level.XpIntoLevel,
            level.XpForNextLevel,
            new RankResponse(rank, nextRank, nextRank is { } n ? Ranks.MinLevel(n) : null),
            stats,
            new StreakResponse(streak.Current, streak.Longest, streak.CompletedToday, streak.PenaltyActive));
    }

    /// <summary>Returns false if the time zone id is unknown.</summary>
    public async Task<bool?> UpdateProfileAsync(int playerId, UpdateProfileRequest request)
    {
        if (!PlayerClock.IsValidTimeZone(request.TimeZoneId))
        {
            return false;
        }

        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return null;
        }

        player.DisplayName = request.DisplayName.Trim();
        player.TimeZoneId = request.TimeZoneId.Trim();
        await db.SaveChangesAsync();
        return true;
    }
}
