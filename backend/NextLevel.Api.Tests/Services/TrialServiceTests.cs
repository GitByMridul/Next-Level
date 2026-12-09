using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NextLevel.Api.Dtos.Completions;
using NextLevel.Api.Game;
using NextLevel.Api.Models;
using NextLevel.Api.Services;
using NextLevel.Api.Tests.Support;

namespace NextLevel.Api.Tests.Services;

public class TrialServiceTests : IDisposable
{
    private readonly FixedTimeProvider _clock = new(new DateTimeOffset(2026, 12, 9, 4, 30, 0, TimeSpan.Zero));
    private readonly TestDatabase _database = new();

    private TrialService Trials() => new(_database.CreateContext(), _clock, NullLogger<TrialService>.Instance);

    private CompletionService Completions() => new(_database.CreateContext(), _clock, NullLogger<CompletionService>.Instance);

    private void NextDay() => _clock.Now = _clock.Now.AddDays(1);

    [Fact]
    public async Task StartedTrial_TracksProgressFromCompletions_AndPaysOnceOnClaim()
    {
        var player = await _database.AddPlayerAsync();
        var quest = await _database.AddQuestAsync(player.Id, category: QuestCategory.Body, xp: 10);
        Assert.Equal(TrialActionStatus.Ok, (await Trials().StartAsync(player.Id, "move-3")).Status); // 3 Body quests in 3 days

        for (var day = 0; day < 3; day++)
        {
            await Completions().CompleteAsync(player.Id, quest.Id, new CompleteQuestRequest());
            NextDay();
        }

        var board = await Trials().GetBoardAsync(player.Id);
        var active = Assert.Single(board!.Active);
        Assert.Equal(TrialStatus.ReadyToClaim, active.Status);

        var claim = await Trials().ClaimAsync(player.Id, active.Id);
        var again = await Trials().ClaimAsync(player.Id, active.Id);

        Assert.Equal(60, claim.Claim!.XpGained);
        Assert.Equal(TrialActionStatus.NotFound, again.Status);
        await using var db = _database.CreateContext();
        var totalXp = await db.Players.Where(p => p.Id == player.Id).Select(p => p.TotalXp).SingleAsync();
        Assert.Equal(3 * 10 + 3 * 10 + 60, totalXp); // 3 quests, 3 Daily Clear bonuses (minimum 10), trial reward
    }

    [Fact]
    public async Task Claim_BeforeTheTargetIsReached_IsRefused()
    {
        var player = await _database.AddPlayerAsync();
        await Trials().StartAsync(player.Id, "show-up-3");
        var id = (await Trials().GetBoardAsync(player.Id))!.Active.Single().Id;

        var result = await Trials().ClaimAsync(player.Id, id);

        Assert.Equal(TrialActionStatus.NotReady, result.Status);
    }

    [Fact]
    public async Task HigherRankTrials_AreLocked_ForANewPlayer()
    {
        var player = await _database.AddPlayerAsync();

        var result = await Trials().StartAsync(player.Id, "habit-21"); // B-rank
        var board = await Trials().GetBoardAsync(player.Id);

        Assert.Equal(TrialActionStatus.Locked, result.Status);
        Assert.True(board!.Library.Single(t => t.Key == "habit-21").Locked);
        Assert.False(board.Library.Single(t => t.Key == "focus-5").Locked); // D-rank: one above E
    }

    [Fact]
    public async Task AtMostThreeTrials_RunAtOnce_AndTheSameOneOnlyOnce()
    {
        var player = await _database.AddPlayerAsync();
        await Trials().StartAsync(player.Id, "show-up-3");

        var duplicate = await Trials().StartAsync(player.Id, "show-up-3");
        await Trials().StartAsync(player.Id, "move-3");
        await Trials().StartAsync(player.Id, "focus-5");
        var fourth = await Trials().StartAsync(player.Id, "apply-7");

        Assert.Equal(TrialActionStatus.AlreadyActive, duplicate.Status);
        Assert.Equal(TrialActionStatus.TooManyActive, fourth.Status);
    }

    [Fact]
    public async Task ExpiredTrial_ShowsAsFailed_AndCanBeRestarted()
    {
        var player = await _database.AddPlayerAsync();
        await Trials().StartAsync(player.Id, "show-up-3");
        _clock.Now = _clock.Now.AddDays(5);

        var board = await Trials().GetBoardAsync(player.Id);
        var restart = await Trials().StartAsync(player.Id, "show-up-3");

        Assert.Equal(TrialStatus.Failed, board!.Active.Single().Status);
        Assert.Equal(TrialActionStatus.Ok, restart.Status);
    }

    public void Dispose() => _database.Dispose();
}
