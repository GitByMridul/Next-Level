using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Data;
using NextLevel.Api.Dtos.Completions;
using NextLevel.Api.Dtos.Quests;
using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Services;

public enum CompleteStatus { Created, AlreadyCompleted, QuestNotFound, QuestInactive, InvalidDate }

public record CompleteResult(CompleteStatus Status, CompleteQuestResponse? Response = null, string? Error = null);

/// <summary>
/// Completing quests: the heart of "the server is the source of truth".
/// - Idempotent: completing the same quest again in the same period returns the existing completion, no extra XP.
/// - Local dates: "today" is computed on the server in the player's time zone.
/// - Concurrency-safe: a unique index plus an atomic SQL increment, so a double-tap can't double the XP.
/// </summary>
public class CompletionService(AppDbContext db, TimeProvider time, ILogger<CompletionService> logger)
{
    /// <summary>How far back a player may log a forgotten completion.</summary>
    public const int MaxBackfillDays = 7;

    public async Task<TodayResponse?> GetTodayAsync(int playerId)
    {
        var player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return null;
        }

        var today = PlayerClock.LocalToday(time, player.TimeZoneId);
        var weekStart = PlayerClock.StartOfWeek(today);

        var quests = await db.Quests.AsNoTracking()
            .Where(q => q.PlayerId == playerId && q.IsActive)
            .OrderBy(q => q.Frequency).ThenBy(q => q.Category).ThenBy(q => q.Title)
            .ToListAsync();

        // One query for every completion that can matter: this week (daily + weekly) or ever (one-off).
        var completions = await db.QuestCompletions.AsNoTracking()
            .Where(c => c.PlayerId == playerId && (c.LocalDate >= weekStart || c.Quest!.Frequency == QuestFrequency.OneOff))
            .ToListAsync();

        var items = quests.Select(quest =>
        {
            var done = completions
                .Where(c => c.QuestId == quest.Id && c.LocalDate <= today && IsInCurrentPeriod(quest.Frequency, c.LocalDate, today))
                .MaxBy(c => c.LocalDate);
            return new TodayQuestResponse(quest.ToResponse(), done is not null, done?.LocalDate, done?.Amount);
        }).ToList();

        return new TodayResponse(today, items);
    }

    public async Task<CompleteResult> CompleteAsync(int playerId, int questId, CompleteQuestRequest request)
    {
        var quest = await db.Quests.AsNoTracking().FirstOrDefaultAsync(q => q.Id == questId && q.PlayerId == playerId);
        if (quest is null)
        {
            return new CompleteResult(CompleteStatus.QuestNotFound);
        }

        if (!quest.IsActive)
        {
            return new CompleteResult(CompleteStatus.QuestInactive, Error: "This quest is deactivated. Reactivate it first.");
        }

        var player = await db.Players.AsNoTracking().FirstAsync(p => p.Id == playerId);
        var today = PlayerClock.LocalToday(time, player.TimeZoneId);
        var date = request.Date ?? today;

        if (date > today)
        {
            return new CompleteResult(CompleteStatus.InvalidDate, Error: "You can't complete a quest in the future.");
        }

        if (date < today.AddDays(-MaxBackfillDays))
        {
            return new CompleteResult(CompleteStatus.InvalidDate, Error: $"Only the last {MaxBackfillDays} days can be logged.");
        }

        var existing = await FindCompletionInPeriodAsync(quest, date);
        if (existing is not null)
        {
            return await AlreadyCompletedAsync(existing, quest, request.Amount);
        }

        var completion = new QuestCompletion
        {
            QuestId = quest.Id,
            PlayerId = playerId,
            LocalDate = date,
            Amount = request.Amount,
            XpAwarded = quest.XpReward,
            CompletedAtUtc = time.GetUtcNow().UtcDateTime,
        };

        // Insert + XP increment succeed or fail together.
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.QuestCompletions.Add(completion);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // A parallel request (double-tap) inserted the same (QuestId, LocalDate) first. That's fine:
            // the database enforced idempotency for us. Return the winner's completion.
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            var winner = await FindCompletionInPeriodAsync(quest, date);
            return await AlreadyCompletedAsync(winner!, quest, amount: null);
        }

        // Atomic "UPDATE Players SET TotalXp = TotalXp + @xp": no read-modify-write race between two quests.
        await db.Players
            .Where(p => p.Id == playerId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.TotalXp, p => p.TotalXp + completion.XpAwarded));
        await transaction.CommitAsync();

        var totalXp = await db.Players.Where(p => p.Id == playerId).Select(p => p.TotalXp).FirstAsync();
        var level = LevelCalculator.FromTotalXp(totalXp).Level;
        var leveledUp = level > LevelCalculator.FromTotalXp(totalXp - completion.XpAwarded).Level;

        logger.LogInformation(
            "Player {PlayerId} completed quest {QuestId} for {Date} (+{Xp} XP, level {Level})",
            playerId, quest.Id, date, completion.XpAwarded, level);

        return new CompleteResult(CompleteStatus.Created, new CompleteQuestResponse(
            ToResponse(completion, quest), AlreadyCompleted: false, completion.XpAwarded, totalXp, level, leveledUp));
    }

    /// <summary>Undo a completion logged by mistake (removes its XP). Returns false if there was nothing to undo.</summary>
    public async Task<bool> UndoAsync(int playerId, int questId, DateOnly? date)
    {
        var quest = await db.Quests.AsNoTracking().FirstOrDefaultAsync(q => q.Id == questId && q.PlayerId == playerId);
        if (quest is null)
        {
            return false;
        }

        var player = await db.Players.AsNoTracking().FirstAsync(p => p.Id == playerId);
        var completion = await FindCompletionInPeriodAsync(quest, date ?? PlayerClock.LocalToday(time, player.TimeZoneId));
        if (completion is null)
        {
            return false;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        db.QuestCompletions.Remove(completion);
        await db.SaveChangesAsync();
        await db.Players
            .Where(p => p.Id == playerId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.TotalXp, p => p.TotalXp - completion.XpAwarded));
        await transaction.CommitAsync();
        return true;
    }

    /// <summary>Daily: same date. Weekly: same Monday-Sunday week. One-off: any date.</summary>
    private Task<QuestCompletion?> FindCompletionInPeriodAsync(Quest quest, DateOnly date)
    {
        var query = db.QuestCompletions.Where(c => c.QuestId == quest.Id);
        query = quest.Frequency switch
        {
            QuestFrequency.Daily => query.Where(c => c.LocalDate == date),
            QuestFrequency.Weekly => WeekFilter(query, date),
            _ => query,
        };
        return query.OrderByDescending(c => c.LocalDate).FirstOrDefaultAsync();

        static IQueryable<QuestCompletion> WeekFilter(IQueryable<QuestCompletion> q, DateOnly d)
        {
            var start = PlayerClock.StartOfWeek(d);
            var end = start.AddDays(6);
            return q.Where(c => c.LocalDate >= start && c.LocalDate <= end);
        }
    }

    private static bool IsInCurrentPeriod(QuestFrequency frequency, DateOnly date, DateOnly today) => frequency switch
    {
        QuestFrequency.Daily => date == today,
        QuestFrequency.Weekly => PlayerClock.StartOfWeek(date) == PlayerClock.StartOfWeek(today),
        _ => true,
    };

    private async Task<CompleteResult> AlreadyCompletedAsync(QuestCompletion existing, Quest quest, double? amount)
    {
        // Repeating the call may update the logged amount (e.g. 2 -> 3 liters) but never adds XP.
        if (amount is not null && amount != existing.Amount)
        {
            db.Attach(existing);
            existing.Amount = amount;
            await db.SaveChangesAsync();
        }

        var totalXp = await db.Players.Where(p => p.Id == existing.PlayerId).Select(p => p.TotalXp).FirstAsync();
        return new CompleteResult(CompleteStatus.AlreadyCompleted, new CompleteQuestResponse(
            ToResponse(existing, quest), AlreadyCompleted: true, XpGained: 0, totalXp,
            LevelCalculator.FromTotalXp(totalXp).Level, LeveledUp: false));
    }

    private static CompletionResponse ToResponse(QuestCompletion c, Quest q) =>
        new(c.Id, c.QuestId, q.Title, q.Category, c.LocalDate, c.Amount, c.XpAwarded, c.CompletedAtUtc);

    /// <summary>SQLite error 19 = constraint violation (here: the unique index). Provider-specific by nature.</summary>
    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteErrorCode: 19 };
}
