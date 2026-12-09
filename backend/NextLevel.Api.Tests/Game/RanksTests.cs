using NextLevel.Api.Game;

namespace NextLevel.Api.Tests.Game;

public class RanksTests
{
    [Theory]
    [InlineData(1, PlayerRank.E)]
    [InlineData(4, PlayerRank.E)]
    [InlineData(5, PlayerRank.D)]
    [InlineData(10, PlayerRank.C)]
    [InlineData(19, PlayerRank.C)]
    [InlineData(20, PlayerRank.B)]
    [InlineData(30, PlayerRank.A)]
    [InlineData(45, PlayerRank.S)]
    [InlineData(999, PlayerRank.S)]
    public void ForLevel_MapsLevelToRank(int level, PlayerRank rank) =>
        Assert.Equal(rank, Ranks.ForLevel(level));

    [Fact]
    public void Next_StopsAtS()
    {
        Assert.Equal(PlayerRank.D, Ranks.Next(PlayerRank.E));
        Assert.Null(Ranks.Next(PlayerRank.S));
    }

    [Fact]
    public void ProgressChange_DetectsLevelAndRankUp()
    {
        // 900 XP = level 4 (rank E); 1000 XP = level 5 (rank D).
        var change = ProgressChange.Between(900, 1000);

        Assert.True(change.LeveledUp);
        Assert.True(change.RankedUp);
        Assert.Equal(PlayerRank.D, change.Rank);
        Assert.Equal(100, change.XpGained);
    }

    [Fact]
    public void ProgressChange_NoChange_WhenXpStaysInsideLevel()
    {
        var change = ProgressChange.Between(10, 50);

        Assert.False(change.LeveledUp);
        Assert.False(change.RankedUp);
    }
}
