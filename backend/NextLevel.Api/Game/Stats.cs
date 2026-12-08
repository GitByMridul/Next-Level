using NextLevel.Api.Models;

namespace NextLevel.Api.Game;

/// <summary>Each quest category grows one stat.</summary>
public static class Stats
{
    public static string NameFor(QuestCategory category) => category switch
    {
        QuestCategory.Body => "Vitality",
        QuestCategory.Mind => "Intellect",
        QuestCategory.Career => "Drive",
        QuestCategory.Discipline => "Discipline",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
    };
}
