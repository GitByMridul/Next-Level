using NextLevel.Api.Game;
using NextLevel.Api.Tests.Support;

namespace NextLevel.Api.Tests.Game;

public class PlayerClockTests
{
    [Theory]
    // India is UTC+5:30, so local midnight is 18:30 UTC the previous day.
    [InlineData("2026-12-08T18:29:59Z", "Asia/Kolkata", "2026-12-08")]
    [InlineData("2026-12-08T18:30:00Z", "Asia/Kolkata", "2026-12-09")]
    // New York in December is UTC-5: 04:59 UTC is still "yesterday" there.
    [InlineData("2026-12-09T04:59:59Z", "America/New_York", "2026-12-08")]
    [InlineData("2026-12-09T05:00:00Z", "America/New_York", "2026-12-09")]
    public void LocalToday_UsesPlayersTimeZone_AtMidnightBoundaries(string utc, string zone, string expected)
    {
        var clock = new FixedTimeProvider(DateTimeOffset.Parse(utc, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(DateOnly.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), PlayerClock.LocalToday(clock, zone));
    }

    [Theory]
    [InlineData("2026-12-07", "2026-12-07")] // Monday
    [InlineData("2026-12-09", "2026-12-07")] // Wednesday
    [InlineData("2026-12-13", "2026-12-07")] // Sunday belongs to the week that started Monday
    public void StartOfWeek_IsMonday(string date, string monday) =>
        Assert.Equal(DateOnly.Parse(monday, System.Globalization.CultureInfo.InvariantCulture),
            PlayerClock.StartOfWeek(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("Asia/Kolkata", true)]
    [InlineData("Europe/Berlin", true)]
    [InlineData("Mars/Olympus", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidTimeZone(string? zone, bool expected) =>
        Assert.Equal(expected, PlayerClock.IsValidTimeZone(zone));
}
