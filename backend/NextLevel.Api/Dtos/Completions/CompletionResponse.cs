using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.Completions;

public record CompletionResponse(
    int Id,
    int QuestId,
    string QuestTitle,
    QuestCategory Category,
    DateOnly LocalDate,
    double? Amount,
    int XpAwarded,
    DateTime CompletedAtUtc);

/// <param name="AlreadyCompleted">True when this call changed nothing (idempotent repeat).</param>
/// <param name="XpGained">XP added by this call, Daily Clear bonus included (0 for a repeat).</param>
/// <param name="DailyClearBonus">Bonus paid because this completion cleared the day (0 if not).</param>
public record CompleteQuestResponse(
    CompletionResponse Completion,
    bool AlreadyCompleted,
    int XpGained,
    int DailyClearBonus,
    int TotalXp,
    int Level,
    bool LeveledUp,
    PlayerRank Rank,
    bool RankedUp);
