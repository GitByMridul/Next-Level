namespace NextLevel.Api.Game;

/// <summary>
/// Converts "now" into the player's local calendar. All game rules work with DateOnly local dates;
/// this is the only place that converts UTC to a time zone.
/// TimeProvider is injected (not DateTime.UtcNow) so tests can freeze the clock.
/// </summary>
public static class PlayerClock
{
    public const string DefaultTimeZoneId = "Asia/Kolkata";

    public static DateOnly LocalToday(TimeProvider time, string timeZoneId) =>
        LocalDate(time.GetUtcNow(), timeZoneId);

    public static DateOnly LocalDate(DateTimeOffset instant, string timeZoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
    }

    public static bool IsValidTimeZone(string? timeZoneId) =>
        !string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);

    /// <summary>Weeks run Monday to Sunday.</summary>
    public static DateOnly StartOfWeek(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
