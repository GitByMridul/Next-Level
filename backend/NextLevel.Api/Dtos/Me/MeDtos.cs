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
    string? MainGoal,
    ContractResponse? Contract);

/// <param name="DayNumber">1 on the first day; stays at Days once the contract is over.</param>
/// <param name="Completed">The last day has passed: the player can sign a new contract.</param>
public record ContractResponse(int Days, DateOnly StartDate, DateOnly EndDate, int DayNumber, bool Completed);

public record AcceptContractRequest
{
    /// <summary>30, 60 or 90.</summary>
    [Required]
    public int Days { get; init; }
}

/// <summary>The player's place among the rivals, plus what the last day did to their power.</summary>
/// <param name="NextMissPenalty">What missing today would cost (it escalates with each day missed in a row).</param>
public record LadderResponse(
    int Rating,
    int Position,
    int Total,
    string Division,
    int LastDayChange,
    int MissedInARow,
    int NextMissPenalty,
    IReadOnlyList<LadderDivisionResponse> Divisions);

public record LadderDivisionResponse(string Name, int MinRating, IReadOnlyList<LadderEntryResponse> Entries);

public record LadderEntryResponse(int Position, string Name, string Title, int Rating, bool IsYou);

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
