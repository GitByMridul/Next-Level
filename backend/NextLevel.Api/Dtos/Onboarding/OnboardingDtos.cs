using System.ComponentModel.DataAnnotations;
using NextLevel.Api.Game;

namespace NextLevel.Api.Dtos.Onboarding;

/// <summary>Answers from the welcome questionnaire. An empty Goals list keeps the starter quests (the "skip" path).</summary>
public record OnboardingRequest
{
    [MaxLength(16)]
    public List<string> Goals { get; init; } = [];

    public Pace Pace { get; init; } = Pace.Steady;

    /// <summary>The one big thing the player is working toward, shown on the dashboard.</summary>
    [StringLength(120)]
    public string? MainGoal { get; init; }
}

/// <summary>The catalog the questionnaire renders. GoalOption/GoalStep are plain records (not EF entities), so they are safe to return.</summary>
public record OnboardingOptionsResponse(IReadOnlyList<GoalOption> Goals);
