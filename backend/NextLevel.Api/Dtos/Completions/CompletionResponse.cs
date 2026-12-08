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
/// <param name="XpGained">XP added by this call (0 for a repeat).</param>
public record CompleteQuestResponse(
    CompletionResponse Completion,
    bool AlreadyCompleted,
    int XpGained,
    int TotalXp,
    int Level,
    bool LeveledUp);
