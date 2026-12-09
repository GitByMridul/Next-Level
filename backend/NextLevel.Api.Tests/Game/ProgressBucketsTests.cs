using NextLevel.Api.Game;

namespace NextLevel.Api.Tests.Game;

public class ProgressBucketsTests
{
    private static readonly DateOnly Today = new(2026, 12, 9); // a Wednesday

    [Fact]
    public void Week_HasSevenDays_MondayToSunday_WithZeroGaps()
    {
        var buckets = ProgressBuckets.Build(ProgressRange.Week, Today, Today,
            [(new DateOnly(2026, 12, 8), 30, 1), (new DateOnly(2026, 12, 8), 25, 0), (new DateOnly(2026, 12, 6), 99, 1)]);

        Assert.Equal(7, buckets.Count);
        Assert.Equal(new DateOnly(2026, 12, 7), buckets[0].Start);
        Assert.Equal(new ProgressBucket(new DateOnly(2026, 12, 8), 55, 1), buckets[1]);
        Assert.Equal(55, buckets.Sum(b => b.Xp)); // last week's 99 is outside the window
    }

    [Fact]
    public void Month_CoversTheWholeCalendarMonth()
    {
        var buckets = ProgressBuckets.Build(ProgressRange.Month, Today, Today, []);

        Assert.Equal(31, buckets.Count);
        Assert.Equal(new DateOnly(2026, 12, 1), buckets[0].Start);
    }

    [Fact]
    public void Overall_GroupsByMonth_FromFirstActivity()
    {
        var buckets = ProgressBuckets.Build(ProgressRange.Overall, Today, new DateOnly(2026, 10, 20),
            [(new DateOnly(2026, 10, 20), 10, 1), (new DateOnly(2026, 10, 31), 20, 1), (Today, 5, 1)]);

        Assert.Equal([new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 1)], buckets.Select(b => b.Start));
        Assert.Equal([30, 0, 5], buckets.Select(b => b.Xp));
    }
}
