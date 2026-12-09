namespace NextLevel.Api.Game;

/// <summary>
/// The Daily Clear: finishing every active daily quest on a day earns a bonus on top of the quests' own XP.
/// One clear, fully visible target per day.
/// </summary>
public static class DailyClearRules
{
    public const double BonusShare = 0.25;
    public const int MinimumBonus = 10;

    /// <summary>25% of the day's daily-quest XP, at least 10.</summary>
    public static int BonusFor(IEnumerable<int> dailyXpRewards) =>
        Math.Max(MinimumBonus, (int)Math.Round(dailyXpRewards.Sum() * BonusShare, MidpointRounding.AwayFromZero));

    public static bool IsCleared(int dailyTotal, int dailyDone) => dailyTotal > 0 && dailyDone >= dailyTotal;
}
