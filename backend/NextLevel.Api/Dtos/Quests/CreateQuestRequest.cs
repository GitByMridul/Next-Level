using System.ComponentModel.DataAnnotations;
using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.Quests;

/// <summary>Body of POST /api/quests. [ApiController] returns 400 automatically if validation fails.</summary>
public record CreateQuestRequest
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Title { get; init; } = string.Empty;

    // Nullable on purpose: a missing non-nullable enum would silently default to 0 (Body).
    // Nullable + [Required] turns "missing" into a 400 instead.
    [Required]
    public QuestCategory? Category { get; init; }

    [Range(1, 1000)]
    public int XpReward { get; init; }

    [Required]
    public QuestFrequency? Frequency { get; init; }

    [Range(0.01, 100000)]
    public double? DailyTarget { get; init; }
}
