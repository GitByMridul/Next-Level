namespace NextLevel.Api.Models;

/// <summary>
/// One completion of a quest on the player's local date.
/// A unique index on (QuestId, LocalDate) makes "complete twice on the same day" impossible at the database level.
/// </summary>
public class QuestCompletion
{
    public int Id { get; set; }
    public int QuestId { get; set; }
    public Quest? Quest { get; set; }
    public int PlayerId { get; set; }

    /// <summary>The day in the player's own time zone (not UTC) that this completion counts for.</summary>
    public DateOnly LocalDate { get; set; }

    /// <summary>Optional amount achieved, e.g. 2.5 liters.</summary>
    public double? Amount { get; set; }

    /// <summary>XP snapshot at completion time, so later changes to the quest's XpReward don't rewrite history.</summary>
    public int XpAwarded { get; set; }

    public DateTime CompletedAtUtc { get; set; }
}
