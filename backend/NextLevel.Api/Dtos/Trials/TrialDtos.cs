using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.Trials;

/// <summary>Everything the Trials screen needs: what you're doing now, and the library.</summary>
public record TrialBoardResponse(
    PlayerRank Rank,
    int MaxActive,
    IReadOnlyList<ActiveTrialResponse> Active,
    IReadOnlyList<TrialCardResponse> Library);

public record ActiveTrialResponse(
    int Id,
    string Key,
    string Title,
    string Description,
    PlayerRank Rank,
    QuestCategory? Category,
    TrialGoal Goal,
    int Target,
    int Progress,
    DateOnly StartDate,
    DateOnly EndDate,
    int DaysLeft,
    TrialStatus Status,
    int XpReward);

public record TrialCardResponse(
    string Key,
    string Title,
    string Description,
    PlayerRank Rank,
    QuestCategory? Category,
    TrialGoal Goal,
    int Target,
    int DurationDays,
    int XpReward,
    bool Locked,
    bool InProgress,
    int TimesCleared);

public record ClaimTrialResponse(int XpGained, int TotalXp, int Level, bool LeveledUp, PlayerRank Rank, bool RankedUp);
