using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Tests.Game;

public class GoalCatalogTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void EveryCategory_HasGoals_AndKeysAreUnique()
    {
        Assert.All(Enum.GetValues<QuestCategory>(), c => Assert.Contains(GoalCatalog.All, g => g.Category == c));
        Assert.Equal(GoalCatalog.All.Count, GoalCatalog.All.Select(g => g.Key).Distinct().Count());
    }

    [Theory]
    [InlineData(Pace.Gentle, "Run 1 km")]
    [InlineData(Pace.Steady, "Run 2 km")]
    [InlineData(Pace.Push, "Run 5 km")]
    public void BuildQuests_UsesThePacesStep(Pace pace, string title)
    {
        var quest = Assert.Single(GoalCatalog.BuildQuests(["run"], pace, Now));

        Assert.Equal(title, quest.Title);
        Assert.Equal(QuestCategory.Body, quest.Category);
        Assert.Equal(QuestFrequency.Daily, quest.Frequency);
    }

    [Fact]
    public void BuildQuests_CarriesTargets_AndIgnoresDuplicates()
    {
        var quests = GoalCatalog.BuildQuests(["water", "water", "read"], Pace.Push, Now);

        Assert.Equal(2, quests.Count);
        Assert.Equal(4, quests[0].DailyTarget);
        Assert.Equal(40, quests[1].DailyTarget);
    }
}
