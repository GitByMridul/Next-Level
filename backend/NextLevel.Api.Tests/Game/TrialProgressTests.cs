using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Tests.Game;

public class TrialProgressTests
{
    private static readonly DateOnly Start = new(2026, 12, 7);
    private static readonly DateOnly End = new(2026, 12, 13);

    private static (DateOnly, QuestCategory) C(int day, QuestCategory category = QuestCategory.Mind) =>
        (new DateOnly(2026, 12, day), category);

    [Fact]
    public void ActiveDays_CountsDistinctDaysInWindow_AnyCategory()
    {
        var trial = new TrialDefinition("t", "T", "", PlayerRank.E, null, TrialGoal.ActiveDays, 5, 7, 10);

        var progress = TrialProgress.Measure(trial, [C(6), C(7), C(7), C(8, QuestCategory.Body), C(14)], Start, End);

        Assert.Equal(2, progress); // Dec 7 and 8; Dec 6 and 14 are outside the window, Dec 7 counts once
    }

    [Fact]
    public void Completions_CountOnlyTheTrialsCategory()
    {
        var trial = new TrialDefinition("t", "T", "", PlayerRank.E, QuestCategory.Career, TrialGoal.Completions, 7, 7, 10);

        var progress = TrialProgress.Measure(trial, [C(7, QuestCategory.Career), C(7, QuestCategory.Career), C(8, QuestCategory.Mind)], Start, End);

        Assert.Equal(2, progress);
    }

    [Theory]
    [InlineData(5, 5, 10, false, TrialStatus.ReadyToClaim)]
    [InlineData(3, 5, 10, false, TrialStatus.InProgress)]
    [InlineData(3, 5, 14, false, TrialStatus.Failed)]       // past the end, short of target
    [InlineData(5, 5, 14, false, TrialStatus.ReadyToClaim)] // reached in time, may still claim late
    [InlineData(5, 5, 10, true, TrialStatus.Cleared)]
    public void StatusOf(int progress, int target, int todayDay, bool cleared, TrialStatus expected) =>
        Assert.Equal(expected, TrialProgress.StatusOf(progress, target, End, new DateOnly(2026, 12, todayDay), cleared));

    [Fact]
    public void Unlocks_UpToOneRankAboveThePlayer()
    {
        var cRank = TrialCatalog.All.First(t => t.Rank == PlayerRank.C);

        Assert.False(TrialCatalog.IsUnlocked(cRank, PlayerRank.E));
        Assert.True(TrialCatalog.IsUnlocked(cRank, PlayerRank.D));
    }

    [Fact]
    public void Catalog_HasUniqueKeys_AndEveryRank()
    {
        Assert.Equal(TrialCatalog.All.Count, TrialCatalog.All.Select(t => t.Key).Distinct().Count());
        Assert.All(Enum.GetValues<PlayerRank>(), rank => Assert.Contains(TrialCatalog.All, t => t.Rank == rank));
    }
}
