using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Data;
using NextLevel.Api.Dtos.Insights;
using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Services.Insights;

/// <summary>Collects the week's numbers from the database, then asks the suggester (whatever implementation is registered).</summary>
public class InsightsService(AppDbContext db, IQuestSuggester suggester, TimeProvider time)
{
    public async Task<WeeklyInsightResponse?> GetWeeklyAsync(int playerId, DateOnly? weekOf)
    {
        var player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return null;
        }

        var today = PlayerClock.LocalToday(time, player.TimeZoneId);
        var weekStart = PlayerClock.StartOfWeek(weekOf ?? today);
        var weekEnd = weekStart.AddDays(6);

        var week = await db.QuestCompletions.AsNoTracking()
            .Where(c => c.PlayerId == playerId && c.LocalDate >= weekStart && c.LocalDate <= weekEnd)
            .Select(c => new { c.LocalDate, c.XpAwarded, c.Quest!.Category })
            .ToListAsync();

        var titles = await db.Quests.AsNoTracking()
            .Where(q => q.PlayerId == playerId && q.IsActive)
            .Select(q => q.Title)
            .ToListAsync();

        var xpByCategory = week.GroupBy(c => c.Category).ToDictionary(g => g.Key, g => g.Sum(c => c.XpAwarded));
        var streak = StreakCalculator.Calculate(await db.GetDailyCompletionDatesAsync(playerId), today);

        var stats = new WeeklyStats(
            weekStart,
            weekEnd,
            xpByCategory,
            week.Count,
            week.Select(c => c.LocalDate).Distinct().Count(),
            DaysElapsed: Math.Clamp(today.DayNumber - weekStart.DayNumber + 1, 0, 7),
            streak.Current,
            titles);

        var insight = suggester.Suggest(stats);

        return new WeeklyInsightResponse(
            weekStart,
            weekEnd,
            xpByCategory.Values.Sum(),
            stats.CompletionCount,
            stats.ActiveDays,
            Enum.GetValues<QuestCategory>()
                .Select(c => new CategoryXpResponse(c, Stats.NameFor(c), xpByCategory.GetValueOrDefault(c)))
                .ToList(),
            insight.Summary,
            insight.Suggestions
                .Select(s => new QuestSuggestionResponse(s.Title, s.Category, s.Frequency, s.XpReward, s.DailyTarget, s.Reason))
                .ToList());
    }

    public async Task<ProgressResponse?> GetProgressAsync(int playerId, ProgressRange range)
    {
        var player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return null;
        }

        var today = PlayerClock.LocalToday(time, player.TimeZoneId);
        var firstCompletion = await db.QuestCompletions.Where(c => c.PlayerId == playerId).MinAsync(c => (DateOnly?)c.LocalDate);
        var firstDay = firstCompletion is { } f && f < today ? f : today;
        var (from, to) = ProgressBuckets.Window(range, today, firstDay);

        // Two small projections (filtered in SQL), merged in memory: completions plus Daily Clear bonuses.
        var completions = await db.QuestCompletions.AsNoTracking()
            .Where(c => c.PlayerId == playerId && c.LocalDate >= from && c.LocalDate <= to)
            .Select(c => new { c.LocalDate, c.XpAwarded })
            .ToListAsync();
        var clears = await db.DailyClears.AsNoTracking()
            .Where(d => d.PlayerId == playerId && d.LocalDate >= from && d.LocalDate <= to)
            .Select(d => new { d.LocalDate, d.BonusXp })
            .ToListAsync();

        var events = completions.Select(c => (c.LocalDate, c.XpAwarded, 1))
            .Concat(clears.Select(d => (d.LocalDate, d.BonusXp, 0)));
        var buckets = ProgressBuckets.Build(range, today, firstDay, events);

        return new ProgressResponse(range, buckets.Sum(b => b.Xp), buckets.Sum(b => b.Completions), buckets);
    }
}
