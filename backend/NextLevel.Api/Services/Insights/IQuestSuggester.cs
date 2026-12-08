using NextLevel.Api.Models;

namespace NextLevel.Api.Services.Insights;

/// <summary>
/// The "AI bridge". Anything that turns a week of stats into a summary and quest suggestions.
/// Today: <see cref="RuleBasedQuestSuggester"/>. Later: an ML.NET/ONNX model or a call to a Python
/// service can implement this same interface and be swapped in with one line in Program.cs.
/// Input and output are plain data (no EF, no HTTP), so any implementation is easy to test.
/// </summary>
public interface IQuestSuggester
{
    WeeklyInsight Suggest(WeeklyStats stats);
}

/// <param name="DaysElapsed">Days of the week so far (1-7): 3 on a Wednesday, 7 for a past week.</param>
public record WeeklyStats(
    DateOnly WeekStart,
    DateOnly WeekEnd,
    IReadOnlyDictionary<QuestCategory, int> XpByCategory,
    int CompletionCount,
    int ActiveDays,
    int DaysElapsed,
    int CurrentStreak,
    IReadOnlyCollection<string> ExistingQuestTitles);

public record WeeklyInsight(string Summary, IReadOnlyList<QuestSuggestion> Suggestions);

public record QuestSuggestion(
    string Title,
    QuestCategory Category,
    QuestFrequency Frequency,
    int XpReward,
    double? DailyTarget,
    string Reason);
