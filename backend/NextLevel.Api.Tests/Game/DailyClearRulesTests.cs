using NextLevel.Api.Game;

namespace NextLevel.Api.Tests.Game;

public class DailyClearRulesTests
{
    [Theory]
    [InlineData(new[] { 40, 40, 40, 25 }, 36)] // 25% of 145 = 36.25
    [InlineData(new[] { 10 }, 10)]              // minimum bonus
    [InlineData(new int[0], 10)]
    public void BonusFor_IsAQuarterOfDailyXp_WithAMinimum(int[] rewards, int bonus) =>
        Assert.Equal(bonus, DailyClearRules.BonusFor(rewards));

    [Theory]
    [InlineData(4, 4, true)]
    [InlineData(4, 3, false)]
    [InlineData(0, 0, false)] // no daily quests: nothing to clear
    public void IsCleared(int total, int done, bool cleared) =>
        Assert.Equal(cleared, DailyClearRules.IsCleared(total, done));
}
