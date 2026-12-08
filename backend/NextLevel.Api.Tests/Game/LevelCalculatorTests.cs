using NextLevel.Api.Game;

namespace NextLevel.Api.Tests.Game;

public class LevelCalculatorTests
{
    [Theory]
    [InlineData(0, 1, 0, 100)]
    [InlineData(99, 1, 99, 100)]
    [InlineData(100, 2, 0, 200)]     // exactly enough XP levels you up
    [InlineData(299, 2, 199, 200)]
    [InlineData(300, 3, 0, 300)]
    [InlineData(4385, 9, 785, 900)]  // 100+200+...+800 = 3600 to reach level 9
    public void FromTotalXp_ReturnsLevelAndProgress(int totalXp, int level, int into, int forNext)
    {
        var info = LevelCalculator.FromTotalXp(totalXp);

        Assert.Equal(new LevelInfo(level, into, forNext), info);
    }

    [Fact]
    public void FromTotalXp_RejectsNegativeXp() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelCalculator.FromTotalXp(-1));
}
