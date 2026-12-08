using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.Insights;

public record WeeklyInsightResponse(
    DateOnly WeekStart,
    DateOnly WeekEnd,
    int TotalXp,
    int CompletionCount,
    int ActiveDays,
    IReadOnlyList<CategoryXpResponse> XpByCategory,
    string Summary,
    IReadOnlyList<QuestSuggestionResponse> Suggestions);

public record CategoryXpResponse(QuestCategory Category, string StatName, int Xp);

public record QuestSuggestionResponse(
    string Title,
    QuestCategory Category,
    QuestFrequency Frequency,
    int XpReward,
    double? DailyTarget,
    string Reason);
