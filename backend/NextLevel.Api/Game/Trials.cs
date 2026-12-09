using NextLevel.Api.Models;

namespace NextLevel.Api.Game;

public enum TrialGoal
{
    /// <summary>Total quest completions in the window.</summary>
    Completions,

    /// <summary>Distinct days with at least one completion in the window.</summary>
    ActiveDays,
}

public enum TrialStatus
{
    InProgress,
    ReadyToClaim,
    Failed,
    Cleared,
}

/// <param name="Category">Only completions of this category count; null = any quest counts.</param>
public record TrialDefinition(
    string Key,
    string Title,
    string Description,
    PlayerRank Rank,
    QuestCategory? Category,
    TrialGoal Goal,
    int Target,
    int DurationDays,
    int XpReward);

/// <summary>
/// The trial library: multi-day challenges graded E to S, covering all four areas of life.
/// Kept in code (not the database) because it is game content, versioned with the rules.
/// </summary>
public static class TrialCatalog
{
    public const int MaxActive = 3;

    public static readonly IReadOnlyList<TrialDefinition> All =
    [
        new("show-up-3", "Show up three days", "Complete at least one quest on three days in a row.", PlayerRank.E, null, TrialGoal.ActiveDays, 3, 3, 60),
        new("move-3", "Move three times", "Three Body quests in three days.", PlayerRank.E, QuestCategory.Body, TrialGoal.Completions, 3, 3, 60),
        new("focus-5", "Five days of focus", "A Mind quest on five of the next seven days.", PlayerRank.D, QuestCategory.Mind, TrialGoal.ActiveDays, 5, 7, 120),
        new("apply-7", "Application sprint", "Seven Career quests in one week.", PlayerRank.D, QuestCategory.Career, TrialGoal.Completions, 7, 7, 150),
        new("lights-out-5", "Lights out", "Five Discipline quests in one week.", PlayerRank.D, QuestCategory.Discipline, TrialGoal.Completions, 5, 7, 120),
        new("streak-14", "Two weeks, no gaps", "At least one quest every day for fourteen days.", PlayerRank.C, null, TrialGoal.ActiveDays, 14, 14, 300),
        new("body-12", "Body on schedule", "Twelve Body quests in two weeks.", PlayerRank.C, QuestCategory.Body, TrialGoal.Completions, 12, 14, 280),
        new("learner-14", "Deep learner", "Fourteen Mind quests in two weeks.", PlayerRank.C, QuestCategory.Mind, TrialGoal.Completions, 14, 14, 300),
        new("habit-21", "Habit forged", "At least one quest every day for 21 days.", PlayerRank.B, null, TrialGoal.ActiveDays, 21, 21, 600),
        new("portfolio-20", "Portfolio push", "Twenty Career quests in three weeks.", PlayerRank.B, QuestCategory.Career, TrialGoal.Completions, 20, 21, 550),
        new("discipline-30", "Iron routine", "Thirty Discipline quests in thirty days.", PlayerRank.A, QuestCategory.Discipline, TrialGoal.Completions, 30, 30, 1000),
        new("balanced-26", "Balanced month", "Active on 26 of the next 30 days.", PlayerRank.A, null, TrialGoal.ActiveDays, 26, 30, 1000),
        new("long-road-60", "The long road", "At least one quest every day for sixty days.", PlayerRank.S, null, TrialGoal.ActiveDays, 60, 60, 2500),
        new("century-300", "Three hundred", "Three hundred quest completions in sixty days.", PlayerRank.S, null, TrialGoal.Completions, 300, 60, 2500),
    ];

    public static TrialDefinition? Find(string key) => All.FirstOrDefault(t => t.Key == key);

    /// <summary>A trial is open up to one rank above the player's own: something to reach for, nothing out of sight.</summary>
    public static bool IsUnlocked(TrialDefinition trial, PlayerRank playerRank) => trial.Rank <= playerRank + 1;
}

/// <summary>Pure progress rules for a trial, given the player's completions.</summary>
public static class TrialProgress
{
    public static int Measure(TrialDefinition trial, IEnumerable<(DateOnly Date, QuestCategory Category)> completions, DateOnly start, DateOnly end)
    {
        var counted = completions.Where(c =>
            c.Date >= start && c.Date <= end && (trial.Category is null || c.Category == trial.Category));

        return trial.Goal == TrialGoal.ActiveDays
            ? counted.Select(c => c.Date).Distinct().Count()
            : counted.Count();
    }

    public static TrialStatus StatusOf(int progress, int target, DateOnly end, DateOnly today, bool cleared)
    {
        if (cleared) return TrialStatus.Cleared;
        if (progress >= target) return TrialStatus.ReadyToClaim;
        return today > end ? TrialStatus.Failed : TrialStatus.InProgress;
    }
}
