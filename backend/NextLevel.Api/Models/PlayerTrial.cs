namespace NextLevel.Api.Models;

public enum PlayerTrialState
{
    Active,
    Cleared,
    Abandoned,
}

/// <summary>A trial a player started. Progress is derived from completions; only the outcome is stored.</summary>
public class PlayerTrial
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public string TrialKey { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public PlayerTrialState State { get; set; }
    public int XpAwarded { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? ClearedAtUtc { get; set; }
}
