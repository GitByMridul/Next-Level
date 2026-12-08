using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Services.Insights;

/// <summary>
/// Simple, explainable rules: find the weakest stat this week and suggest quests from a catalog for it.
/// Pure and stateless, so it is registered as a Singleton.
/// </summary>
public class RuleBasedQuestSuggester : IQuestSuggester
{
    public const int MaxSuggestions = 3;

    private static readonly IReadOnlyDictionary<QuestCategory, QuestSuggestion[]> Catalog = new Dictionary<QuestCategory, QuestSuggestion[]>
    {
        [QuestCategory.Body] =
        [
            new("30-minute workout", QuestCategory.Body, QuestFrequency.Daily, 40, null, ""),
            new("Drink 3 liters of water", QuestCategory.Body, QuestFrequency.Daily, 20, 3, ""),
            new("10-minute walk after dinner", QuestCategory.Body, QuestFrequency.Daily, 15, null, ""),
        ],
        [QuestCategory.Mind] =
        [
            new("Study block (45 min)", QuestCategory.Mind, QuestFrequency.Daily, 40, null, ""),
            new("Read 20 pages", QuestCategory.Mind, QuestFrequency.Daily, 25, 20, ""),
            new("Write a journal entry", QuestCategory.Mind, QuestFrequency.Daily, 15, null, ""),
        ],
        [QuestCategory.Career] =
        [
            new("Send 2 job applications", QuestCategory.Career, QuestFrequency.Daily, 40, 2, ""),
            new("1 hour of portfolio work", QuestCategory.Career, QuestFrequency.Daily, 40, null, ""),
            new("Practice 3 interview questions", QuestCategory.Career, QuestFrequency.Daily, 30, 3, ""),
        ],
        [QuestCategory.Discipline] =
        [
            new("In bed by 23:30", QuestCategory.Discipline, QuestFrequency.Daily, 25, null, ""),
            new("Wake up by 07:00", QuestCategory.Discipline, QuestFrequency.Daily, 25, null, ""),
            new("Under 2 hours of social media", QuestCategory.Discipline, QuestFrequency.Daily, 20, null, ""),
        ],
    };

    public WeeklyInsight Suggest(WeeklyStats stats)
    {
        var xp = Enum.GetValues<QuestCategory>().ToDictionary(c => c, c => stats.XpByCategory.GetValueOrDefault(c));
        var totalXp = xp.Values.Sum();
        var ranked = xp.OrderBy(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => kv.Key).ToList();
        var weakest = ranked[0];
        var strongest = ranked[^1];

        var existing = stats.ExistingQuestTitles.Select(t => t.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var suggestions = new List<QuestSuggestion>();

        // Rule 1: two quests for the weakest stat.
        AddFromCatalog(weakest, 2, xp[weakest] == 0
            ? $"You earned no {Stats.NameFor(weakest)} XP this week."
            : $"{Stats.NameFor(weakest)} is your weakest stat this week ({xp[weakest]} XP).");

        // Rule 2: active on fewer than half the days so far -> suggest a small, easy daily win.
        if (stats.ActiveDays * 2 < stats.DaysElapsed)
        {
            AddFromCatalog(QuestCategory.Discipline, 1, $"Active on {stats.ActiveDays} of {stats.DaysElapsed} days so far: a small daily win rebuilds the habit.");
        }

        // Rule 3: fill up with the second-weakest stat.
        AddFromCatalog(ranked[1], MaxSuggestions - suggestions.Count, $"{Stats.NameFor(ranked[1])} could use a boost too.");

        return new WeeklyInsight(BuildSummary(stats, totalXp, strongest, weakest), suggestions.Take(MaxSuggestions).ToList());

        void AddFromCatalog(QuestCategory category, int count, string reason)
        {
            var picks = Catalog[category]
                .Where(s => !existing.Contains(s.Title) && suggestions.All(x => x.Title != s.Title))
                .Take(Math.Max(0, count));
            suggestions.AddRange(picks.Select(s => s with { Reason = reason }));
        }
    }

    private static string BuildSummary(WeeklyStats stats, int totalXp, QuestCategory strongest, QuestCategory weakest)
    {
        if (stats.CompletionCount == 0)
        {
            return "No quests completed this week yet. Pick one small quest and start today.";
        }

        var streak = stats.CurrentStreak >= 3 ? $" Your streak is at {stats.CurrentStreak} days, keep it going." : string.Empty;
        return $"This week: {totalXp} XP from {stats.CompletionCount} completions, active on {stats.ActiveDays} of {stats.DaysElapsed} days. " +
               $"Strongest stat: {Stats.NameFor(strongest)}. Needs attention: {Stats.NameFor(weakest)}.{streak}";
    }
}
