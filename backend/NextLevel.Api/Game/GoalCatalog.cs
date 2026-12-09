using NextLevel.Api.Models;

namespace NextLevel.Api.Game;

/// <summary>How hard the first quests are. Start gentle and raise it once the habit is routine.</summary>
public enum Pace
{
    Gentle,
    Steady,
    Push,
}

/// <summary>One concrete, measurable version of a goal ("Run 2 km", not "get fit").</summary>
public record GoalStep(string Title, double? Target = null);

public record GoalOption(string Key, QuestCategory Category, int XpReward, GoalStep Gentle, GoalStep Steady, GoalStep Push)
{
    public GoalStep For(Pace pace) => pace switch
    {
        Pace.Gentle => Gentle,
        Pace.Push => Push,
        _ => Steady,
    };
}

/// <summary>
/// The goals the welcome questionnaire offers. Lives on the server (not in Angular) so the quests
/// it creates are always valid and the client only ever sends keys. Pure data, no I/O: easy to unit test.
/// </summary>
public static class GoalCatalog
{
    public static IReadOnlyList<GoalOption> All { get; } =
    [
        new("run", QuestCategory.Body, 40, new("Run 1 km"), new("Run 2 km"), new("Run 5 km")),
        new("workout", QuestCategory.Body, 40, new("20-minute workout"), new("30-minute workout"), new("45-minute workout")),
        new("water", QuestCategory.Body, 20, new("Drink 2 liters of water", 2), new("Drink 3 liters of water", 3), new("Drink 4 liters of water", 4)),
        new("steps", QuestCategory.Body, 25, new("Walk 5,000 steps", 5000), new("Walk 8,000 steps", 8000), new("Walk 12,000 steps", 12000)),

        new("study", QuestCategory.Mind, 40, new("Focused study, 25 min"), new("Focused study, 45 min"), new("Focused study, 90 min")),
        new("read", QuestCategory.Mind, 25, new("Read 10 pages", 10), new("Read 20 pages", 20), new("Read 40 pages", 40)),
        new("code", QuestCategory.Mind, 40, new("Code for 30 min"), new("Code for 1 hour"), new("Code for 2 hours")),
        new("journal", QuestCategory.Mind, 15, new("Journal for 5 minutes"), new("Journal for 10 minutes"), new("Journal a full page")),

        new("apply", QuestCategory.Career, 40, new("Send 1 job application", 1), new("Send 2 job applications", 2), new("Send 5 job applications", 5)),
        new("portfolio", QuestCategory.Career, 40, new("Portfolio work, 30 min"), new("Portfolio work, 1 hour"), new("Portfolio work, 2 hours")),
        new("interview", QuestCategory.Career, 30, new("Practise 1 interview question", 1), new("Practise 3 interview questions", 3), new("Practise 5 interview questions", 5)),
        new("network", QuestCategory.Career, 25, new("Message 1 person in your field", 1), new("Message 2 people in your field", 2), new("Message 3 people in your field", 3)),

        new("sleep", QuestCategory.Discipline, 25, new("In bed by 00:00"), new("In bed by 23:30"), new("In bed by 23:00")),
        new("wake", QuestCategory.Discipline, 25, new("Up by 08:00"), new("Up by 07:00"), new("Up by 06:00")),
        new("screen", QuestCategory.Discipline, 30, new("Screen time under 4 h"), new("Screen time under 3 h"), new("Screen time under 2 h")),
        new("budget", QuestCategory.Discipline, 20, new("Log today's spending"), new("Log spending, stay in budget"), new("Log spending, no impulse buys")),
    ];

    private static readonly Dictionary<string, GoalOption> ByKey = All.ToDictionary(g => g.Key);

    public static bool Contains(string key) => ByKey.ContainsKey(key);

    /// <summary>Daily quests for the picked goal keys at the chosen pace. Duplicates are ignored; unknown keys must be rejected by the caller.</summary>
    public static List<Quest> BuildQuests(IEnumerable<string> keys, Pace pace, DateTime nowUtc) =>
        keys.Distinct()
            .Select(key => ByKey[key])
            .Select(goal =>
            {
                var step = goal.For(pace);
                return new Quest
                {
                    Title = step.Title,
                    Category = goal.Category,
                    XpReward = goal.XpReward,
                    Frequency = QuestFrequency.Daily,
                    DailyTarget = step.Target,
                    CreatedAtUtc = nowUtc,
                };
            })
            .ToList();
}
