namespace NextLevel.Api.Models;

/// <summary>Record of a cleared day (all daily quests done) and the bonus it paid. Unique per player per local date.</summary>
public class DailyClear
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public DateOnly LocalDate { get; set; }
    public int BonusXp { get; set; }
    public DateTime ClearedAtUtc { get; set; }
}
