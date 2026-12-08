using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.Quests;

/// <summary>What the API returns for a quest. Like an Angular interface for a response.</summary>
public record QuestResponse(
    int Id,
    string Title,
    QuestCategory Category,
    int XpReward,
    QuestFrequency Frequency,
    double? DailyTarget,
    bool IsActive);
