namespace NextLevel.Api.Game;

/// <param name="Rating">Current power. Decides the player's place on the ladder.</param>
/// <param name="LastDayChange">What yesterday (the last finished day) added or took away.</param>
/// <param name="MissedInARow">Finished days in a row with no daily quest done.</param>
public readonly record struct PowerInfo(int Rating, int LastDayChange, int MissedInARow);

/// <summary>
/// Power: the score that can go DOWN (XP never does). Derived from history, never stored, so it can't drift.
/// Only finished days count: today is still open. Input dates are local dates, like the streak rules.
/// </summary>
public static class PowerCalculator
{
    public const int StartRating = 100;
    public const int ClearedDay = 3;      // every daily quest done
    public const int ActiveDay = 1;       // at least one daily quest done
    public const int MissStep = 4;        // 1st missed day -4, 2nd in a row -8, 3rd -12 ...
    public const int MaxMissPenalty = 20;
    public const int WeekBonus = 5;       // Mon-Sun with 5+ cleared days
    public const int WeekPenalty = 5;     // Mon-Sun with 2 or fewer active days

    public static PowerInfo Calculate(DateOnly start, DateOnly today, IReadOnlySet<DateOnly> activeDays, IReadOnlySet<DateOnly> clearedDays)
    {
        var rating = StartRating;
        var missed = 0;
        var last = 0;

        for (var day = start; day < today; day = day.AddDays(1))
        {
            int change;
            if (clearedDays.Contains(day))
            {
                change = ClearedDay;
                missed = 0;
            }
            else if (activeDays.Contains(day))
            {
                change = ActiveDay;
                missed = 0;
            }
            else
            {
                missed++;
                change = -MissPenalty(missed);
            }

            // Weekly review on Sunday, only for weeks that started on or after the contract.
            var monday = day.AddDays(-6);
            if (day.DayOfWeek == DayOfWeek.Sunday && monday >= start)
            {
                change += WeekResult(monday, activeDays, clearedDays);
            }

            rating = Math.Max(0, rating + change);
            last = change;
        }

        return new PowerInfo(rating, last, missed);
    }

    /// <summary>The cost of the n-th missed day in a row: it escalates so one miss never becomes a habit.</summary>
    public static int MissPenalty(int missedInARow) => Math.Min(MissStep * missedInARow, MaxMissPenalty);

    public static int WeekResult(DateOnly monday, IReadOnlySet<DateOnly> activeDays, IReadOnlySet<DateOnly> clearedDays)
    {
        var week = Enumerable.Range(0, 7).Select(monday.AddDays).ToList();
        var cleared = week.Count(clearedDays.Contains);
        var active = week.Count(d => activeDays.Contains(d) || clearedDays.Contains(d));
        return cleared >= 5 ? WeekBonus : active <= 2 ? -WeekPenalty : 0;
    }
}

public record Rival(string Name, string Title, int Rating);

public record Division(string Name, int MinRating);

/// <summary>The rivals the player climbs past. Original characters with fixed power, so the ladder is a fixed target.</summary>
public static class Ladder
{
    /// <summary>Highest first. A new player (power 100) starts at the bottom of Contender.</summary>
    public static IReadOnlyList<Division> Divisions { get; } =
    [
        new("Legend", 500),
        new("Vanguard", 400),
        new("Elite", 300),
        new("Challenger", 200),
        new("Contender", 100),
        new("Rookie", 0),
    ];

    public static IReadOnlyList<Rival> Rivals { get; } =
    [
        new("Kaien Mor", "Has not missed a day in three years", 590),
        new("Isolde Vane", "Reads before sunrise", 545),
        new("Tetsu Arakawa", "Runs in any weather", 510),
        new("Sera Lindqvist", "Coder, climber, early sleeper", 485),
        new("Haruto Kiriya", "Turns every deadline into a plan", 460),
        new("Noor Calder", "Phone stays in another room", 440),
        new("Mika Sorensen", "Strongest lifter in the gym", 415),
        new("Juno Okafor", "Fifty applications, zero excuses", 390),
        new("Ren Hayama", "Chess at breakfast", 365),
        new("Viktor Drozdov", "Cold showers, hot coffee", 340),
        new("Lena Moreau", "Finishes what she starts", 320),
        new("Taro Ishida", "Steady as a metronome", 305),
        new("Amara Quinn", "Back from a long slump", 285),
        new("Kenji Mori", "Studies on the train", 260),
        new("Zara Holt", "Never skips leg day", 240),
        new("Felix Brandt", "Budget spreadsheet enthusiast", 215),
        new("Priya Nair", "Three good weeks in a row", 190),
        new("Sol Navarro", "Trying to sleep before midnight", 165),
        new("Yuki Sato", "Just found her rhythm", 140),
        new("Owen Pike", "Starts strong on Mondays", 115),
        new("Ines Duarte", "Restarting after a bad month", 90),
        new("Rafi Kahn", "Skipped three days, came back", 70),
        new("Bo Lindgren", "Busy, but still here", 45),
        new("Theo Grant", "Signed up, then disappeared", 20),
    ];

    public static Division DivisionFor(int rating) => Divisions.First(d => rating >= d.MinRating);

    /// <summary>1-based place among rivals. Ties go to the rival: you have to beat a score to pass it.</summary>
    public static int PositionFor(int rating) => Rivals.Count(r => r.Rating >= rating) + 1;
}

/// <summary>The commitment signed after the rule book. Only these lengths are offered.</summary>
public static class Contracts
{
    public static readonly int[] Lengths = [30, 60, 90];
}
