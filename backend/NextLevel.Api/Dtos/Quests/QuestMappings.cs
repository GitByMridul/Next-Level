using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.Quests;

/// <summary>Entity -> DTO mapping, written by hand (no AutoMapper needed at this size).</summary>
public static class QuestMappings
{
    public static QuestResponse ToResponse(this Quest q) =>
        new(q.Id, q.Title, q.Category, q.XpReward, q.Frequency, q.DailyTarget, q.IsActive);
}
