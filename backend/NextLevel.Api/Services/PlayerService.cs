using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Data;
using NextLevel.Api.Dtos.Me;
using NextLevel.Api.Dtos.Onboarding;
using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Services;

/// <summary>Builds the player summary: level, stats and streak are all derived here, never stored.</summary>
public enum OnboardingStatus { Done, PlayerNotFound, AlreadyDone, UnknownGoal }

public enum ContractStatus { Signed, PlayerNotFound, InvalidLength, StillRunning }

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
            new StreakResponse(streak.Current, streak.Longest, streak.CompletedToday, streak.PenaltyActive),
            player.MainGoal,
            ToContract(player, today));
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

    /// <summary>
    /// Turns questionnaire answers into daily quests. Picked goals replace the starter quests that were
    /// never completed (nothing to lose: they have no history). No goals = keep the starter quests.
    /// </summary>
    public async Task<OnboardingStatus> CompleteOnboardingAsync(int playerId, OnboardingRequest request)
    {
        if (!request.Goals.All(GoalCatalog.Contains))
        {
            return OnboardingStatus.UnknownGoal;
        }

        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return OnboardingStatus.PlayerNotFound;
        }

        if (player.OnboardedAtUtc is not null)
        {
            return OnboardingStatus.AlreadyDone;
        }

        var now = time.GetUtcNow().UtcDateTime;
        if (request.Goals.Count > 0)
        {
            var unused = await db.Quests.Where(q => q.PlayerId == playerId && !q.Completions.Any()).ToListAsync();
            db.Quests.RemoveRange(unused);
            player.Quests.AddRange(GoalCatalog.BuildQuests(request.Goals, request.Pace, now));
        }

        player.MainGoal = string.IsNullOrWhiteSpace(request.MainGoal) ? null : request.MainGoal.Trim();
        player.OnboardedAtUtc = now;
        // One SaveChanges = one transaction: the old quests are never removed without the new ones being added.
        await db.SaveChangesAsync();
        return OnboardingStatus.Done;
    }

    /// <summary>Signs a contract starting today. A running contract must be finished first (no escaping a bad week).</summary>
    public async Task<ContractStatus> AcceptContractAsync(int playerId, int days)
    {
        if (!Contracts.Lengths.Contains(days))
        {
            return ContractStatus.InvalidLength;
        }

        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return ContractStatus.PlayerNotFound;
        }

        var today = PlayerClock.LocalToday(time, player.TimeZoneId);
        if (ToContract(player, today) is { Completed: false })
        {
            return ContractStatus.StillRunning;
        }

        player.ContractDays = days;
        player.ContractStartDate = today;
        player.PowerStartDate ??= today;
        await db.SaveChangesAsync();
        return ContractStatus.Signed;
    }

    public async Task<LadderResponse?> GetLadderAsync(int playerId)
    {
        var player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return null;
        }

        var today = PlayerClock.LocalToday(time, player.TimeZoneId);
        var power = new PowerInfo(PowerCalculator.StartRating, 0, 0);
        if (player.PowerStartDate is { } start)
        {
            // Two small queries of dates only; the day-by-day rules run in memory (pure, unit-tested).
            var active = (await db.GetDailyCompletionDatesAsync(playerId)).ToHashSet();
            var cleared = (await db.DailyClears.AsNoTracking()
                .Where(c => c.PlayerId == playerId && c.LocalDate >= start)
                .Select(c => c.LocalDate)
                .ToListAsync()).ToHashSet();
            power = PowerCalculator.Calculate(start, today, active, cleared);
        }

        var position = Ladder.PositionFor(power.Rating);
        var entries = Ladder.Rivals
            .Select(r => (r.Name, r.Title, r.Rating, IsYou: false))
            .Append((Name: player.DisplayName, Title: "You", power.Rating, IsYou: true))
            // Ties: the rival stays ahead (same rule as PositionFor).
            .OrderByDescending(e => e.Rating).ThenBy(e => e.IsYou)
            .Select((e, i) => new LadderEntryResponse(i + 1, e.Name, e.Title, e.Rating, e.IsYou))
            .ToList();

        var divisions = Ladder.Divisions
            .Select(d => new LadderDivisionResponse(d.Name, d.MinRating,
                entries.Where(e => Ladder.DivisionFor(e.Rating) == d).ToList()))
            .ToList();

        return new LadderResponse(
            power.Rating,
            position,
            entries.Count,
            Ladder.DivisionFor(power.Rating).Name,
            power.LastDayChange,
            power.MissedInARow,
            PowerCalculator.MissPenalty(power.MissedInARow + 1),
            divisions);
    }

    private static ContractResponse? ToContract(Player player, DateOnly today)
    {
        if (player.ContractDays is not { } days || player.ContractStartDate is not { } start)
        {
            return null;
        }

        var end = start.AddDays(days - 1);
        var dayNumber = Math.Clamp(today.DayNumber - start.DayNumber + 1, 1, days);
        return new ContractResponse(days, start, end, dayNumber, today > end);
    }
}
