using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Game;
using NextLevel.Api.Models;

namespace NextLevel.Api.Data;

/// <summary>Creates a demo player with 30 days of history (for screenshots and demos). Idempotent.</summary>
public static class DemoDataSeeder
{
    public const string DemoEmail = "demo@nextlevel.dev";
    public const string DemoPassword = "Demo1234!";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<Player> hasher, TimeProvider time, ILogger logger)
    {
        if (await db.Players.AnyAsync(p => p.Email == DemoEmail))
        {
            return;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var player = new Player
        {
            Email = DemoEmail,
            DisplayName = "Demo Player",
            TimeZoneId = "Asia/Kolkata",
            CreatedAtUtc = now.AddDays(-30),
            OnboardedAtUtc = now.AddDays(-30),
            MainGoal = "Land an Angular + .NET role",
            ContractDays = 90,
            ContractStartDate = DateOnly.FromDateTime(now.AddDays(-30)),
            PowerStartDate = DateOnly.FromDateTime(now.AddDays(-30)),
        };
        player.PasswordHash = hasher.HashPassword(player, DemoPassword);

        var quests = new List<Quest>
        {
            new() { Title = "30-minute workout", Category = QuestCategory.Body, XpReward = 40, Frequency = QuestFrequency.Daily },
            new() { Title = "Drink 3 liters of water", Category = QuestCategory.Body, XpReward = 20, Frequency = QuestFrequency.Daily, DailyTarget = 3 },
            new() { Title = "Study block (45 min)", Category = QuestCategory.Mind, XpReward = 40, Frequency = QuestFrequency.Daily },
            new() { Title = "Read 20 pages", Category = QuestCategory.Mind, XpReward = 25, Frequency = QuestFrequency.Daily },
            new() { Title = "Send 2 job applications", Category = QuestCategory.Career, XpReward = 40, Frequency = QuestFrequency.Daily, DailyTarget = 2 },
            new() { Title = "Ship a portfolio feature", Category = QuestCategory.Career, XpReward = 100, Frequency = QuestFrequency.Weekly },
            new() { Title = "In bed by 23:30", Category = QuestCategory.Discipline, XpReward = 25, Frequency = QuestFrequency.Daily },
        };
        foreach (var quest in quests)
        {
            quest.CreatedAtUtc = player.CreatedAtUtc;
            player.Quests.Add(quest);
        }

        // Save first so the player and quests get their ids.
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var today = PlayerClock.LocalToday(time, player.TimeZoneId);
        var random = new Random(42); // fixed seed: same demo data every time
        var completions = new List<QuestCompletion>();
        for (var daysAgo = 29; daysAgo >= 0; daysAgo--)
        {
            var date = today.AddDays(-daysAgo);
            if (daysAgo is 12 or 13) continue; // a deliberate gap, so the streak history is realistic

            foreach (var quest in quests)
            {
                var doIt = quest.Frequency == QuestFrequency.Daily
                    ? random.NextDouble() < 0.7
                    : date.DayOfWeek == DayOfWeek.Saturday;
                if (!doIt) continue;

                completions.Add(new QuestCompletion
                {
                    QuestId = quest.Id,
                    PlayerId = player.Id,
                    LocalDate = date,
                    Amount = quest.DailyTarget,
                    XpAwarded = quest.XpReward,
                    CompletedAtUtc = now.AddDays(-daysAgo),
                });
            }
        }

        db.QuestCompletions.AddRange(completions);
        player.TotalXp = completions.Sum(c => c.XpAwarded);
        await db.SaveChangesAsync();

        logger.LogInformation("Seeded demo player {Email} with {Count} completions", DemoEmail, completions.Count);
    }
}
