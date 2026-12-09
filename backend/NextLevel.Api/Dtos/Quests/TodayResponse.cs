namespace NextLevel.Api.Dtos.Quests;

/// <summary>Dashboard view: active quests and whether each is done for its current period.</summary>
public record TodayResponse(DateOnly Today, IReadOnlyList<TodayQuestResponse> Quests, DailyClearResponse DailyClear);

/// <param name="Bonus">XP paid (if cleared) or on offer (if not yet) for clearing today.</param>
public record DailyClearResponse(int DailyTotal, int DailyDone, bool Cleared, int Bonus);

/// <param name="IsDone">Daily: done today. Weekly: done this week (Mon-Sun). One-off: ever done.</param>
public record TodayQuestResponse(QuestResponse Quest, bool IsDone, DateOnly? CompletedOn, double? Amount);
