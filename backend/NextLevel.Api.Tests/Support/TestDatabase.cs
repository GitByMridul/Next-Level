using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Data;
using NextLevel.Api.Models;

namespace NextLevel.Api.Tests.Support;

/// <summary>
/// A real SQLite database living in memory for one test. Using the real provider (not EF's InMemory provider)
/// means unique indexes, transactions and SQL translation behave exactly like production.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDatabase()
    {
        _connection.Open(); // the in-memory DB lives as long as this connection stays open
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public async Task<Player> AddPlayerAsync(string email = "max@example.com", string timeZoneId = "Asia/Kolkata")
    {
        await using var db = CreateContext();
        var player = new Player { Email = email, DisplayName = "Max", TimeZoneId = timeZoneId, PasswordHash = "x" };
        db.Players.Add(player);
        await db.SaveChangesAsync();
        return player;
    }

    public async Task<Quest> AddQuestAsync(int playerId, QuestFrequency frequency = QuestFrequency.Daily, int xp = 50, QuestCategory category = QuestCategory.Body)
    {
        await using var db = CreateContext();
        var quest = new Quest { PlayerId = playerId, Title = $"{frequency} quest", Category = category, XpReward = xp, Frequency = frequency };
        db.Quests.Add(quest);
        await db.SaveChangesAsync();
        return quest;
    }

    public void Dispose() => _connection.Dispose();
}
