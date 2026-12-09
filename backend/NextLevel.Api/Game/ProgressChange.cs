namespace NextLevel.Api.Game;

/// <summary>What an XP change did to the player: used to trigger level-up and rank-up moments in the UI.</summary>
public readonly record struct ProgressChange(int XpGained, int TotalXp, int Level, bool LeveledUp, PlayerRank Rank, bool RankedUp)
{
    public static ProgressChange Between(int totalBefore, int totalAfter)
    {
        var before = LevelCalculator.FromTotalXp(Math.Max(0, totalBefore)).Level;
        var after = LevelCalculator.FromTotalXp(Math.Max(0, totalAfter)).Level;
        return new ProgressChange(
            totalAfter - totalBefore,
            totalAfter,
            after,
            after > before,
            Ranks.ForLevel(after),
            Ranks.ForLevel(after) > Ranks.ForLevel(before));
    }
}
