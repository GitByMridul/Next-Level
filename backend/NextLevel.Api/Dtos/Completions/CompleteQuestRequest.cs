using System.ComponentModel.DataAnnotations;

namespace NextLevel.Api.Dtos.Completions;

/// <summary>Body of POST /api/quests/{id}/complete. Both fields optional.</summary>
public record CompleteQuestRequest
{
    /// <summary>Local date to complete for. Defaults to "today" in the player's time zone.</summary>
    public DateOnly? Date { get; init; }

    [Range(0, 1_000_000)]
    public double? Amount { get; init; }
}
