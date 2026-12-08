namespace NextLevel.Api.Game;

/// <param name="Current">Consecutive days up to today (or up to yesterday, if today is not done yet).</param>
/// <param name="Longest">Longest run ever.</param>
/// <param name="CompletedToday">At least one daily quest done today.</param>
/// <param name="PenaltyActive">The player missed yesterday and hasn't recovered today: the streak was reset.</param>
public readonly record struct StreakInfo(int Current, int Longest, bool CompletedToday, bool PenaltyActive);

/// <summary>
/// Streak rules. Input dates are already in the player's local time zone, so this code
/// never thinks about time zones (that happens once, in <see cref="PlayerClock"/>).
/// </summary>
public static class StreakCalculator
{
    public static StreakInfo Calculate(IEnumerable<DateOnly> completionDates, DateOnly today)
    {
        var days = completionDates.Where(d => d <= today).ToHashSet();
        if (days.Count == 0)
        {
            return new StreakInfo(0, 0, false, false);
        }

        var completedToday = days.Contains(today);

        // Today isn't over yet: if it isn't done, the streak can still continue from yesterday.
        var current = 0;
        for (var day = completedToday ? today : today.AddDays(-1); days.Contains(day); day = day.AddDays(-1))
        {
            current++;
        }

        var longest = 0;
        var run = 0;
        DateOnly? previous = null;
        foreach (var day in days.Order())
        {
            run = previous is { } p && p.AddDays(1) == day ? run + 1 : 1;
            longest = Math.Max(longest, run);
            previous = day;
        }

        return new StreakInfo(current, longest, completedToday, PenaltyActive: current == 0);
    }
}
