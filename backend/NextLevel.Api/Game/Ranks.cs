namespace NextLevel.Api.Game;

/// <summary>Letter ranks, lowest to highest. Earned through levels, never lost.</summary>
public enum PlayerRank
{
    E,
    D,
    C,
    B,
    A,
    S,
}

/// <summary>
/// Level thresholds for each rank. Early ranks come fast (a quick first win), later ones take months.
/// With about 250 XP a day: D in ~4 days, C in ~3 weeks, B in ~2.5 months, A in ~6 months, S in about a year.
/// </summary>
public static class Ranks
{
    private static readonly int[] MinLevels = [1, 5, 10, 20, 30, 45];

    public static int MinLevel(PlayerRank rank) => MinLevels[(int)rank];

    public static PlayerRank ForLevel(int level)
    {
        var rank = PlayerRank.E;
        foreach (var candidate in Enum.GetValues<PlayerRank>())
        {
            if (level >= MinLevel(candidate))
            {
                rank = candidate;
            }
        }
        return rank;
    }

    public static PlayerRank? Next(PlayerRank rank) => rank == PlayerRank.S ? null : rank + 1;
}
