using NextLevel.Api.Models;
using NextLevel.Api.Services.Insights;

namespace NextLevel.Api.Tests.Services;

public class RuleBasedQuestSuggesterTests
{
    private readonly RuleBasedQuestSuggester _suggester = new();

    private static WeeklyStats Stats(Dictionary<QuestCategory, int> xp, int activeDays = 5, int daysElapsed = 7, string[]? titles = null) =>
        new(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), xp, CompletionCount: 10, activeDays, daysElapsed, CurrentStreak: 5, titles ?? []);

    [Fact]
    public void SuggestsQuestsForTheWeakestCategory()
    {
        var stats = Stats(new() { [QuestCategory.Body] = 200, [QuestCategory.Mind] = 150, [QuestCategory.Discipline] = 100 });

        var insight = _suggester.Suggest(stats);

        Assert.All(insight.Suggestions.Take(2), s => Assert.Equal(QuestCategory.Career, s.Category));
        Assert.Contains("Drive", insight.Summary);
    }

    [Fact]
    public void NeverSuggestsAQuestThePlayerAlreadyHas()
    {
        var stats = Stats(new() { [QuestCategory.Body] = 200, [QuestCategory.Mind] = 150, [QuestCategory.Discipline] = 100 },
            titles: ["send 2 job applications"]); // case-insensitive match

        var insight = _suggester.Suggest(stats);

        Assert.DoesNotContain(insight.Suggestions, s => s.Title == "Send 2 job applications");
    }

    [Fact]
    public void ReturnsAtMostThreeSuggestions_WithReasons()
    {
        var insight = _suggester.Suggest(Stats([], activeDays: 1));

        Assert.InRange(insight.Suggestions.Count, 1, RuleBasedQuestSuggester.MaxSuggestions);
        Assert.All(insight.Suggestions, s => Assert.False(string.IsNullOrWhiteSpace(s.Reason)));
    }

    [Fact]
    public void LowActivity_AddsAnEasyDisciplineQuest()
    {
        var stats = Stats(new() { [QuestCategory.Discipline] = 500 }, activeDays: 1, daysElapsed: 6);

        var insight = _suggester.Suggest(stats);

        Assert.Contains(insight.Suggestions, s => s.Category == QuestCategory.Discipline);
    }

    [Fact]
    public void EmptyWeek_HasEncouragingSummary()
    {
        var insight = _suggester.Suggest(Stats([]) with { CompletionCount = 0 });

        Assert.StartsWith("No quests completed", insight.Summary);
    }
}
