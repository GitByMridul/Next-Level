using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NextLevel.Api.Dtos.Completions;
using NextLevel.Api.Models;
using NextLevel.Api.Services;
using NextLevel.Api.Tests.Support;

namespace NextLevel.Api.Tests.Services;

public class CompletionServiceTests : IDisposable
{
    // 2026-12-09 10:00 in India (Wednesday).
    private readonly FixedTimeProvider _clock = new(new DateTimeOffset(2026, 12, 9, 4, 30, 0, TimeSpan.Zero));
    private readonly TestDatabase _database = new();

    private CompletionService CreateService() =>
        new(_database.CreateContext(), _clock, NullLogger<CompletionService>.Instance);

    private async Task<int> TotalXpAsync(int playerId)
    {
        await using var db = _database.CreateContext();
        return await db.Players.Where(p => p.Id == playerId).Select(p => p.TotalXp).SingleAsync();
    }

    [Fact]
    public async Task Complete_AwardsXpOnce_WhenCalledTwiceOnSameDay()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id, xp: 50);

        var first = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());
        var second = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());

        Assert.Equal(CompleteStatus.Created, first.Status);
        Assert.Equal(CompleteStatus.AlreadyCompleted, second.Status);
        Assert.Equal(0, second.Response!.XpGained);
        Assert.Equal(first.Response!.Completion.Id, second.Response.Completion.Id);
        Assert.Equal(50 + 13, await TotalXpAsync(player.Id)); // quest XP + Daily Clear bonus (25% of 50, rounded), once
    }

    [Fact]
    public async Task Complete_UsesPlayersLocalDate_NotUtcDate()
    {
        // 23:00 UTC on Dec 8 is already 04:30 on Dec 9 in India.
        _clock.Now = new DateTimeOffset(2026, 12, 8, 23, 0, 0, TimeSpan.Zero);
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id);

        var result = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());

        Assert.Equal(new DateOnly(2026, 12, 9), result.Response!.Completion.LocalDate);
    }

    [Fact]
    public async Task DailyQuest_CanBeCompletedAgainTheNextDay()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id, xp: 50);

        await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest { Date = new DateOnly(2026, 12, 8) });
        var today = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());

        Assert.Equal(CompleteStatus.Created, today.Status);
        Assert.Equal(2 * (50 + 13), await TotalXpAsync(player.Id)); // each day: quest XP + that day's clear bonus
    }

    [Fact]
    public async Task WeeklyQuest_CountsOncePerWeek()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id, QuestFrequency.Weekly, xp: 100);

        await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest { Date = new DateOnly(2026, 12, 7) }); // Monday
        var sameWeek = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());                     // Wednesday
        var lastWeek = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest { Date = new DateOnly(2026, 12, 6) }); // Sunday before

        Assert.Equal(CompleteStatus.AlreadyCompleted, sameWeek.Status);
        Assert.Equal(CompleteStatus.Created, lastWeek.Status);
        Assert.Equal(200, await TotalXpAsync(player.Id));
    }

    [Fact]
    public async Task Complete_RejectsFutureDates_AndTooOldDates()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id);

        var future = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest { Date = new DateOnly(2026, 12, 10) });
        var tooOld = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest { Date = new DateOnly(2026, 12, 1) });

        Assert.Equal(CompleteStatus.InvalidDate, future.Status);
        Assert.Equal(CompleteStatus.InvalidDate, tooOld.Status);
        Assert.Equal(0, await TotalXpAsync(player.Id));
    }

    [Fact]
    public async Task Complete_AnotherPlayersQuest_IsNotFound()
    {
        var owner = await _database.AddPlayerAsync("owner@example.com");
        var intruder = await _database.AddPlayerAsync("intruder@example.com");
        var quest = await _database.AddQuestAsync(owner.Id);

        var result = await CreateService().CompleteAsync(intruder.Id, quest.Id, new CompleteQuestRequest());

        Assert.Equal(CompleteStatus.QuestNotFound, result.Status);
    }

    [Fact]
    public async Task Complete_ReportsLevelUp()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id, xp: 100); // 100 XP = level 1 -> 2

        var result = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());

        Assert.True(result.Response!.LeveledUp);
        Assert.Equal(2, result.Response.Level);
    }

    [Fact]
    public async Task Undo_RemovesCompletionAndItsXp()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id, xp: 50);
        await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());

        var undone = await CreateService().UndoAsync(player.Id, quest.Id, date: null);
        var undoneAgain = await CreateService().UndoAsync(player.Id, quest.Id, date: null);

        Assert.True(undone);
        Assert.False(undoneAgain);
        Assert.Equal(0, await TotalXpAsync(player.Id));
    }

    [Fact]
    public async Task Today_ShowsDoneStatusPerFrequency()
    {
        var player = await _database.AddPlayerAsync();
        var daily = await _database.AddQuestAsync(player.Id, QuestFrequency.Daily);
        var weekly = await _database.AddQuestAsync(player.Id, QuestFrequency.Weekly);
        await CreateService().CompleteAsync(player.Id, daily.Id, new CompleteQuestRequest { Date = new DateOnly(2026, 12, 8) }); // yesterday
        await CreateService().CompleteAsync(player.Id, weekly.Id, new CompleteQuestRequest { Date = new DateOnly(2026, 12, 8) }); // this week

        var today = await CreateService().GetTodayAsync(player.Id);

        Assert.False(today!.Quests.Single(q => q.Quest.Id == daily.Id).IsDone);
        Assert.True(today.Quests.Single(q => q.Quest.Id == weekly.Id).IsDone);
    }

    [Fact]
    public async Task CompletingTheLastDailyQuest_PaysTheDailyClearBonusOnce()
    {
        var player = await _database.AddPlayerAsync();
        var first = await _database.AddQuestAsync(player.Id, xp: 40);
        var second = await _database.AddQuestAsync(player.Id, xp: 40);

        var notYet = await CreateService().CompleteAsync(player.Id, first.Id, new CompleteQuestRequest());
        var clearing = await CreateService().CompleteAsync(player.Id, second.Id, new CompleteQuestRequest());
        var repeat = await CreateService().CompleteAsync(player.Id, second.Id, new CompleteQuestRequest());

        Assert.Equal(0, notYet.Response!.DailyClearBonus);
        Assert.Equal(20, clearing.Response!.DailyClearBonus); // 25% of 80
        Assert.Equal(60, clearing.Response.XpGained);         // quest XP + bonus
        Assert.Equal(0, repeat.Response!.DailyClearBonus);
        Assert.Equal(100, await TotalXpAsync(player.Id));
    }

    [Fact]
    public async Task UndoingADailyQuest_TakesBackTheDailyClearBonus()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id, xp: 40);
        await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest()); // 40 + 10 bonus

        await CreateService().UndoAsync(player.Id, quest.Id, date: null);
        var today = await CreateService().GetTodayAsync(player.Id);

        Assert.Equal(0, await TotalXpAsync(player.Id));
        Assert.False(today!.DailyClear.Cleared);
    }

    [Fact]
    public async Task WeeklyAndOneOffQuests_DoNotCountTowardTheDailyClear()
    {
        var player = await _database.AddPlayerAsync();
        var daily = await _database.AddQuestAsync(player.Id, QuestFrequency.Daily, xp: 40);
        var weekly = await _database.AddQuestAsync(player.Id, QuestFrequency.Weekly, xp: 100);

        var weeklyResult = await CreateService().CompleteAsync(player.Id, weekly.Id, new CompleteQuestRequest());
        var dailyResult = await CreateService().CompleteAsync(player.Id, daily.Id, new CompleteQuestRequest());

        Assert.Equal(0, weeklyResult.Response!.DailyClearBonus);
        Assert.Equal(10, dailyResult.Response!.DailyClearBonus);
    }

    [Fact]
    public async Task SideTask_DoneOnAnEarlierDay_LeavesTheTodayList()
    {
        var player = await _database.AddPlayerAsync();
        var task = await _database.AddQuestAsync(player.Id, QuestFrequency.OneOff);
        await CreateService().CompleteAsync(player.Id, task.Id, new CompleteQuestRequest { Date = new DateOnly(2026, 12, 8) });

        var today = await CreateService().GetTodayAsync(player.Id);

        Assert.DoesNotContain(today!.Quests, q => q.Quest.Id == task.Id);
    }

    [Fact]
    public async Task Complete_ReportsRankUp()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id, QuestFrequency.Weekly, xp: 1000); // 1000 XP = level 5 = rank D

        var result = await CreateService().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());

        Assert.True(result.Response!.RankedUp);
        Assert.Equal(NextLevel.Api.Game.PlayerRank.D, result.Response.Rank);
    }

    public void Dispose() => _database.Dispose();
}
