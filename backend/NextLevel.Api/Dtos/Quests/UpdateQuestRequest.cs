using System.ComponentModel.DataAnnotations;
using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.Quests;

/// <summary>Body of PUT /api/quests/{id}. PUT replaces all editable fields.</summary>
public record UpdateQuestRequest
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Title { get; init; } = string.Empty;

    [Required]
    public QuestCategory? Category { get; init; }

    [Range(1, 1000)]
    public int XpReward { get; init; }

    [Required]
    public QuestFrequency? Frequency { get; init; }

    [Range(0.01, 100000)]
    public double? DailyTarget { get; init; }
}
