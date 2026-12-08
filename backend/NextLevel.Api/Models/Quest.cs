namespace NextLevel.Api.Models;

/// <summary>A real-life task the player repeats (daily/weekly) or does once. EF Core entity, never returned directly.</summary>
public class Quest
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player? Player { get; set; }

    public string Title { get; set; } = string.Empty;
    public QuestCategory Category { get; set; }
    public int XpReward { get; set; }
    public QuestFrequency Frequency { get; set; }

    /// <summary>Optional numeric goal, e.g. 3 (liters of water). Null = simple done/not-done quest.</summary>
    public double? DailyTarget { get; set; }

    /// <summary>Soft delete flag: deactivated quests keep their history.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public List<QuestCompletion> Completions { get; set; } = [];
}
