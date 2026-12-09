namespace NextLevel.Api.Game;

public enum ProgressRange { Week, Month, Overall }

/// <summary>One bar of the progress chart: a day (Week, Month) or a calendar month (Overall).</summary>
public record ProgressBucket(DateOnly Start, int Xp, int Completions);

/// <summary>
/// Groups earned XP into chart buckets. Pure (no database, no clock) so it is unit-tested directly,
/// like StreakCalculator. Empty days/months are kept as zero bars: a gap is information too.
/// </summary>
public static class ProgressBuckets
{
    /// <summary>The date window a range covers. Overall starts at the month of the first activity.</summary>
    public static (DateOnly From, DateOnly To) Window(ProgressRange range, DateOnly today, DateOnly firstDay) => range switch
    {
        ProgressRange.Week => (PlayerClock.StartOfWeek(today), PlayerClock.StartOfWeek(today).AddDays(6)),
        ProgressRange.Month => (new DateOnly(today.Year, today.Month, 1), new DateOnly(today.Year, today.Month, 1).AddMonths(1).AddDays(-1)),
        _ => (new DateOnly(firstDay.Year, firstDay.Month, 1), today),
    };

    public static IReadOnlyList<ProgressBucket> Build(
        ProgressRange range, DateOnly today, DateOnly firstDay, IEnumerable<(DateOnly Date, int Xp, int Completions)> events)
    {
        var (from, to) = Window(range, today, firstDay);
        var byMonth = range == ProgressRange.Overall;
        DateOnly KeyOf(DateOnly d) => byMonth ? new DateOnly(d.Year, d.Month, 1) : d;

        var totals = events
            .Where(e => e.Date >= from && e.Date <= to)
            .GroupBy(e => KeyOf(e.Date))
            .ToDictionary(g => g.Key, g => (Xp: g.Sum(e => e.Xp), Completions: g.Sum(e => e.Completions)));

        var buckets = new List<ProgressBucket>();
        for (var start = from; start <= to; start = byMonth ? start.AddMonths(1) : start.AddDays(1))
        {
            var t = totals.GetValueOrDefault(start);
            buckets.Add(new ProgressBucket(start, t.Xp, t.Completions));
        }
        return buckets;
    }
}
