using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Models;

namespace NextLevel.Api.Data;

/// <summary>Small reusable queries shared by several services.</summary>
public static class DbQueries
{
    /// <summary>Distinct local dates on which the player completed at least one daily quest (input for streaks).</summary>
    public static async Task<List<DateOnly>> GetDailyCompletionDatesAsync(this AppDbContext db, int playerId) =>
        await db.QuestCompletions
            .AsNoTracking()
            .Where(c => c.PlayerId == playerId && c.Quest!.Frequency == QuestFrequency.Daily)
            .Select(c => c.LocalDate)
            .Distinct()
            .ToListAsync();
}
