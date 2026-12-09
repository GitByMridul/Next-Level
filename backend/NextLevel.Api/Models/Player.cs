namespace NextLevel.Api.Models;

/// <summary>A user of the app. Level, stats and streak are derived from completions, not stored.</summary>
public class Player
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>IANA time zone id, e.g. "Asia/Kolkata". Decides what "today" means for this player.</summary>
    public string TimeZoneId { get; set; } = "Asia/Kolkata";

    /// <summary>Running XP total. Stored (denormalized) so /api/me does not sum every completion.</summary>
    public int TotalXp { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    /// <summary>When the welcome questionnaire was answered (or skipped). Null = show it after login.</summary>
    public DateTime? OnboardedAtUtc { get; set; }

    /// <summary>The player's own words for what they are working toward, from the questionnaire.</summary>
    public string? MainGoal { get; set; }

    /// <summary>Length of the signed contract (30, 60 or 90 days). Null = not signed yet.</summary>
    public int? ContractDays { get; set; }

    /// <summary>Local date the current contract started.</summary>
    public DateOnly? ContractStartDate { get; set; }

    /// <summary>Local date of the FIRST contract: power is counted from here, across renewals.</summary>
    public DateOnly? PowerStartDate { get; set; }

    public List<Quest> Quests { get; set; } = [];
}
