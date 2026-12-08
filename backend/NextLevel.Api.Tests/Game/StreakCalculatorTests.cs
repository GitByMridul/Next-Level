using NextLevel.Api.Game;

namespace NextLevel.Api.Tests.Game;

public class StreakCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 9);

    private static DateOnly[] DaysAgo(params int[] offsets) => offsets.Select(o => Today.AddDays(-o)).ToArray();

    [Fact]
    public void NoHistory_IsZero_WithoutPenalty()
    {
        var streak = StreakCalculator.Calculate([], Today);

        Assert.Equal(new StreakInfo(0, 0, false, false), streak);
    }

    [Fact]
    public void ConsecutiveDaysIncludingToday_Count()
    {
        var streak = StreakCalculator.Calculate(DaysAgo(0, 1, 2), Today);

        Assert.Equal(3, streak.Current);
        Assert.True(streak.CompletedToday);
        Assert.False(streak.PenaltyActive);
    }

    [Fact]
    public void TodayNotDoneYet_StreakStillCountsFromYesterday()
    {
        var streak = StreakCalculator.Calculate(DaysAgo(1, 2), Today);

        Assert.Equal(2, streak.Current);
        Assert.False(streak.CompletedToday);
        Assert.False(streak.PenaltyActive); // the day isn't over: no penalty yet
    }

    [Fact]
    public void MissedYesterday_ResetsStreak_AndShowsPenalty()
    {
        var streak = StreakCalculator.Calculate(DaysAgo(2, 3, 4), Today);

        Assert.Equal(0, streak.Current);
        Assert.Equal(3, streak.Longest); // progress is never erased: the record stays
        Assert.True(streak.PenaltyActive);
    }

    [Fact]
    public void DoingTodayAfterAMiss_ClearsPenalty()
    {
        var streak = StreakCalculator.Calculate(DaysAgo(0, 2, 3), Today);

        Assert.Equal(1, streak.Current);
        Assert.False(streak.PenaltyActive);
    }

    [Fact]
    public void Longest_FindsBestRunAcrossGaps()
    {
        var streak = StreakCalculator.Calculate(DaysAgo(0, 1, 5, 6, 7, 8, 20), Today);

        Assert.Equal(2, streak.Current);
        Assert.Equal(4, streak.Longest);
    }

    [Fact]
    public void DuplicateAndFutureDates_AreIgnored()
    {
        var dates = DaysAgo(0, 0, 1).Append(Today.AddDays(1));

        var streak = StreakCalculator.Calculate(dates, Today);

        Assert.Equal(2, streak.Current);
        Assert.Equal(2, streak.Longest);
    }
}
