using System.ComponentModel.DataAnnotations;
using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.Me;

/// <summary>Everything the dashboard header needs in one call.</summary>
public record PlayerSummaryResponse(
    string DisplayName,
    string Email,
    string TimeZoneId,
    DateOnly Today,
    int TotalXp,
    int Level,
    int XpIntoLevel,
    int XpForNextLevel,
    RankResponse Rank,
    IReadOnlyList<StatResponse> Stats,
    StreakResponse Streak,
    string? MainGoal);

/// <param name="NextRankLevel">Level that unlocks the next rank; null at S.</param>
public record RankResponse(PlayerRank Current, PlayerRank? Next, int? NextRankLevel);

public record StatResponse(QuestCategory Category, string Name, int Xp, int Level);

public record StreakResponse(int Current, int Longest, bool CompletedToday, bool PenaltyActive);

public record UpdateProfileRequest
{
    [Required, StringLength(40, MinimumLength = 2)]
    public string DisplayName { get; init; } = string.Empty;

    [Required, StringLength(64)]
    public string TimeZoneId { get; init; } = string.Empty;
}
