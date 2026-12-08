namespace NextLevel.Api.Dtos.Quests;

/// <summary>Dashboard view: active quests and whether each is done for its current period.</summary>
public record TodayResponse(DateOnly Today, IReadOnlyList<TodayQuestResponse> Quests);

/// <param name="IsDone">Daily: done today. Weekly: done this week (Mon-Sun). One-off: ever done.</param>
public record TodayQuestResponse(QuestResponse Quest, bool IsDone, DateOnly? CompletedOn, double? Amount);
