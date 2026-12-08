namespace NextLevel.Api.Game;

/// <param name="Level">Current level, starting at 1.</param>
/// <param name="XpIntoLevel">XP earned inside the current level.</param>
/// <param name="XpForNextLevel">XP the current level needs in total before the next level.</param>
public readonly record struct LevelInfo(int Level, int XpIntoLevel, int XpForNextLevel);

/// <summary>
/// The one place the XP curve lives. Rule: level N needs 100 * N XP to reach level N+1
/// (level 1 -> 2 needs 100, 2 -> 3 needs 200, ...). Pure function: easy to unit test.
/// </summary>
public static class LevelCalculator
{
    public const int XpPerLevelStep = 100;

    public static int XpToAdvanceFrom(int level) => XpPerLevelStep * level;

    public static LevelInfo FromTotalXp(int totalXp)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalXp);

        var level = 1;
        var remaining = totalXp;
        while (remaining >= XpToAdvanceFrom(level))
        {
            remaining -= XpToAdvanceFrom(level);
            level++;
        }

        return new LevelInfo(level, remaining, XpToAdvanceFrom(level));
    }
}
