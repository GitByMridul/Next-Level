using NextLevel.Api.Game;

namespace NextLevel.Api.Tests.Game;

public class PowerCalculatorTests
{
    // 2026-12-07 is a Monday.
    private static readonly DateOnly Monday = new(2026, 12, 7);
    private static readonly HashSet<DateOnly> None = [];

    private static HashSet<DateOnly> Days(params int[] offsets) => offsets.Select(o => Monday.AddDays(o)).ToHashSet();

    [Fact]
    public void Today_DoesNotCount_UntilItIsOver()
    {
        var power = PowerCalculator.Calculate(Monday, Monday, None, None);

        Assert.Equal(new PowerInfo(PowerCalculator.StartRating, 0, 0), power);
    }

    [Fact]
    public void ClearedAndActiveDays_AddPower()
    {
        var power = PowerCalculator.Calculate(Monday, Monday.AddDays(2), activeDays: Days(0, 1), clearedDays: Days(0));

        Assert.Equal(100 + 3 + 1, power.Rating);
        Assert.Equal(1, power.LastDayChange);
    }

    [Fact]
    public void MissedDaysInARow_CostMoreEachDay()
    {
        var power = PowerCalculator.Calculate(Monday, Monday.AddDays(3), None, None);

        Assert.Equal(100 - 4 - 8 - 12, power.Rating);
        Assert.Equal(-12, power.LastDayChange);
        Assert.Equal(3, power.MissedInARow);
    }

    [Fact]
    public void MissPenalty_IsCapped() => Assert.Equal(PowerCalculator.MaxMissPenalty, PowerCalculator.MissPenalty(50));

    [Fact]
    public void ADoneDay_ResetsTheMissRun()
    {
        var power = PowerCalculator.Calculate(Monday, Monday.AddDays(4), activeDays: Days(2), clearedDays: None);

        Assert.Equal(100 - 4 - 8 + 1 - 4, power.Rating);
        Assert.Equal(1, power.MissedInARow);
    }

    [Fact]
    public void StrongWeek_PaysABonusOnSunday()
    {
        var all = Days(0, 1, 2, 3, 4, 5, 6);

        var power = PowerCalculator.Calculate(Monday, Monday.AddDays(7), all, all);

        Assert.Equal(100 + 7 * 3 + PowerCalculator.WeekBonus, power.Rating);
    }

    [Fact]
    public void Rating_NeverGoesBelowZero()
    {
        var power = PowerCalculator.Calculate(Monday, Monday.AddDays(60), None, None);

        Assert.Equal(0, power.Rating);
    }

    [Theory]
    [InlineData(100, "Contender")]
    [InlineData(99, "Rookie")]
    [InlineData(500, "Legend")]
    public void DivisionFor_UsesMinimumRatings(int rating, string division) =>
        Assert.Equal(division, Ladder.DivisionFor(rating).Name);

    [Fact]
    public void Ties_GoToTheRival()
    {
        var rival = Ladder.Rivals[^1];

        Assert.Equal(Ladder.PositionFor(rival.Rating + 1) + 1, Ladder.PositionFor(rival.Rating));
    }
}
