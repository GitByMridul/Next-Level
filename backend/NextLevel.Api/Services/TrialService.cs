using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Data;
using NextLevel.Api.Dtos.Trials;
using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Services;

public enum TrialActionStatus { Ok, NotFound, Locked, AlreadyActive, TooManyActive, NotReady }

public record TrialActionResult(TrialActionStatus Status, ClaimTrialResponse? Claim = null, string? Error = null);

/// <summary>
/// Multi-day trials. Only the start and the outcome are stored; progress is always re-derived
/// from quest completions, so it can't drift from what the player actually did.
/// </summary>
public class TrialService(AppDbContext db, TimeProvider time, ILogger<TrialService> logger)
{
    public async Task<TrialBoardResponse?> GetBoardAsync(int playerId)
    {
        var player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        if (player is null)
        {
            return null;
        }

        var today = PlayerClock.LocalToday(time, player.TimeZoneId);
        var rank = Ranks.ForLevel(LevelCalculator.FromTotalXp(player.TotalXp).Level);

        var trials = await db.PlayerTrials.AsNoTracking()
            .Where(t => t.PlayerId == playerId && t.State != PlayerTrialState.Abandoned)
            .ToListAsync();

        var active = trials.Where(t => t.State == PlayerTrialState.Active).ToList();
        var completions = await CompletionsSinceAsync(playerId, active.Select(t => t.StartDate).DefaultIfEmpty(today).Min());

        var activeResponses = active
            .Select(t => (Entity: t, Definition: TrialCatalog.Find(t.TrialKey)))
            .Where(x => x.Definition is not null)
            .Select(x => ToActiveResponse(x.Entity, x.Definition!, completions, today))
            .OrderBy(t => t.Status == TrialStatus.ReadyToClaim ? 0 : t.Status == TrialStatus.InProgress ? 1 : 2)
            .ThenBy(t => t.EndDate)
            .ToList();

        var library = TrialCatalog.All
            .Select(d => new TrialCardResponse(
                d.Key, d.Title, d.Description, d.Rank, d.Category, d.Goal, d.Target, d.DurationDays, d.XpReward,
                Locked: !TrialCatalog.IsUnlocked(d, rank),
                InProgress: active.Any(t => t.TrialKey == d.Key),
                TimesCleared: trials.Count(t => t.TrialKey == d.Key && t.State == PlayerTrialState.Cleared)))
            .ToList();

        return new TrialBoardResponse(rank, TrialCatalog.MaxActive, activeResponses, library);
    }

    public async Task<TrialActionResult> StartAsync(int playerId, string key)
    {
        var definition = TrialCatalog.Find(key);
        if (definition is null)
        {
            return new TrialActionResult(TrialActionStatus.NotFound);
        }

        var player = await db.Players.AsNoTracking().FirstAsync(p => p.Id == playerId);
        var rank = Ranks.ForLevel(LevelCalculator.FromTotalXp(player.TotalXp).Level);
        if (!TrialCatalog.IsUnlocked(definition, rank))
        {
            return new TrialActionResult(TrialActionStatus.Locked, Error: $"Reach rank {definition.Rank - 1} to unlock this trial.");
        }

        var active = await db.PlayerTrials
            .Where(t => t.PlayerId == playerId && t.State == PlayerTrialState.Active)
            .ToListAsync();
        var today = PlayerClock.LocalToday(time, player.TimeZoneId);

        // A failed run of the same trial is closed automatically, so it can be retried right away.
        foreach (var expired in active.Where(t => t.TrialKey == key && t.EndDate < today))
        {
            expired.State = PlayerTrialState.Abandoned;
        }

        var stillActive = active.Where(t => t.State == PlayerTrialState.Active).ToList();
        if (stillActive.Any(t => t.TrialKey == key))
        {
            return new TrialActionResult(TrialActionStatus.AlreadyActive, Error: "This trial is already running.");
        }

        if (stillActive.Count >= TrialCatalog.MaxActive)
        {
            return new TrialActionResult(TrialActionStatus.TooManyActive,
                Error: $"You can run {TrialCatalog.MaxActive} trials at once. Finish or drop one first.");
        }

        db.PlayerTrials.Add(new PlayerTrial
        {
            PlayerId = playerId,
            TrialKey = key,
            StartDate = today,
            EndDate = today.AddDays(definition.DurationDays - 1),
            State = PlayerTrialState.Active,
            StartedAtUtc = time.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync();
        return new TrialActionResult(TrialActionStatus.Ok);
    }

    public async Task<TrialActionResult> ClaimAsync(int playerId, int playerTrialId)
    {
        var trial = await db.PlayerTrials.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == playerTrialId && t.PlayerId == playerId && t.State == PlayerTrialState.Active);
        var definition = trial is null ? null : TrialCatalog.Find(trial.TrialKey);
        if (trial is null || definition is null)
        {
            return new TrialActionResult(TrialActionStatus.NotFound);
        }

        var completions = await CompletionsSinceAsync(playerId, trial.StartDate);
        if (TrialProgress.Measure(definition, completions, trial.StartDate, trial.EndDate) < definition.Target)
        {
            return new TrialActionResult(TrialActionStatus.NotReady, Error: "This trial isn't complete yet.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Conditional update: only the first claim flips Active -> Cleared, so a double-click pays once.
        var flipped = await db.PlayerTrials
            .Where(t => t.Id == trial.Id && t.State == PlayerTrialState.Active)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.State, PlayerTrialState.Cleared)
                .SetProperty(t => t.XpAwarded, definition.XpReward)
                .SetProperty(t => t.ClearedAtUtc, now));
        if (flipped == 0)
        {
            return new TrialActionResult(TrialActionStatus.NotFound);
        }

        await db.Players.Where(p => p.Id == playerId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.TotalXp, p => p.TotalXp + definition.XpReward));
        await transaction.CommitAsync();

        var total = await db.Players.Where(p => p.Id == playerId).Select(p => p.TotalXp).FirstAsync();
        var change = ProgressChange.Between(total - definition.XpReward, total);
        logger.LogInformation("Player {PlayerId} cleared trial {Trial} (+{Xp} XP)", playerId, definition.Key, definition.XpReward);

        return new TrialActionResult(TrialActionStatus.Ok, new ClaimTrialResponse(
            change.XpGained, change.TotalXp, change.Level, change.LeveledUp, change.Rank, change.RankedUp));
    }

    /// <summary>Drop a running (or failed) trial. Nothing is deducted.</summary>
    public async Task<bool> AbandonAsync(int playerId, int playerTrialId) =>
        await db.PlayerTrials
            .Where(t => t.Id == playerTrialId && t.PlayerId == playerId && t.State == PlayerTrialState.Active)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.State, PlayerTrialState.Abandoned)) > 0;

    private async Task<List<(DateOnly Date, QuestCategory Category)>> CompletionsSinceAsync(int playerId, DateOnly from)
    {
        var rows = await db.QuestCompletions.AsNoTracking()
            .Where(c => c.PlayerId == playerId && c.LocalDate >= from)
            .Select(c => new { c.LocalDate, c.Quest!.Category })
            .ToListAsync();
        return rows.Select(r => (r.LocalDate, r.Category)).ToList();
    }

    private static ActiveTrialResponse ToActiveResponse(
        PlayerTrial trial, TrialDefinition d, List<(DateOnly Date, QuestCategory Category)> completions, DateOnly today)
    {
        var progress = TrialProgress.Measure(d, completions, trial.StartDate, trial.EndDate);
        var status = TrialProgress.StatusOf(progress, d.Target, trial.EndDate, today, cleared: false);
        var daysLeft = Math.Max(0, trial.EndDate.DayNumber - today.DayNumber + 1);
        return new ActiveTrialResponse(
            trial.Id, d.Key, d.Title, d.Description, d.Rank, d.Category, d.Goal, d.Target,
            Math.Min(progress, d.Target), trial.StartDate, trial.EndDate, daysLeft, status, d.XpReward);
    }
}
