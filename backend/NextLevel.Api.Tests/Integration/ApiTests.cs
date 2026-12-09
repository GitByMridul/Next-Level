using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using NextLevel.Api.Dtos.Auth;
using NextLevel.Api.Dtos.Completions;
using NextLevel.Api.Dtos.History;
using NextLevel.Api.Dtos.Insights;
using NextLevel.Api.Dtos.Me;
using NextLevel.Api.Dtos.Onboarding;
using NextLevel.Api.Dtos.Quests;
using NextLevel.Api.Dtos.Trials;
using NextLevel.Api.Game;
using NextLevel.Api.Models;
using NextLevel.Api.Tests.Support;

namespace NextLevel.Api.Tests.Integration;

/// <summary>
/// End-to-end tests through the real HTTP pipeline. IClassFixture shares one API instance
/// (and one database) across these tests; each test registers its own player, so they don't interfere.
/// </summary>
public class ApiTests(NextLevelApiFactory factory) : IClassFixture<NextLevelApiFactory>
{
    private static readonly System.Text.Json.JsonSerializerOptions Json = JsonDefaults.Options;

    private static CreateQuestRequest NewQuest(string title = "Read 20 pages", int xp = 30) => new()
    {
        Title = title,
        Category = QuestCategory.Mind,
        XpReward = xp,
        Frequency = QuestFrequency.Daily,
    };

    [Fact]
    public async Task Health_IsPublic()
    {
        var response = await factory.CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/me")]
    [InlineData("/api/quests")]
    [InlineData("/api/history")]
    [InlineData("/api/insights/weekly")]
    [InlineData("/api/insights/progress")]
    public async Task ProtectedEndpoints_Return401_WithoutToken(string url)
    {
        var response = await factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_GivesStarterQuests_AndLevelOne()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var me = await client.GetFromJsonAsync<PlayerSummaryResponse>("/api/me", Json);
        var quests = await client.GetFromJsonAsync<List<QuestResponse>>("/api/quests", Json);

        Assert.Equal(1, me!.Level);
        Assert.Equal(0, me.TotalXp);
        Assert.Equal(4, me.Stats.Count);
        Assert.Equal(4, quests!.Count);
    }

    [Fact]
    public async Task Register_IsNotOnboarded_UntilQuestionnaireIsAnswered()
    {
        var register = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = $"new-{Guid.NewGuid():N}@example.com",
            Password = "Password123!",
            DisplayName = "Newcomer",
        });
        var auth = await register.Content.ReadFromJsonAsync<AuthResponse>(Json);

        Assert.False(auth!.Onboarded);
    }

    [Fact]
    public async Task Onboarding_ReplacesStarterQuests_WithPickedGoals_Once()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var answers = new OnboardingRequest { Goals = ["run", "read"], Pace = Pace.Gentle, MainGoal = "  Run a 10k  " };

        var first = await client.PostAsJsonAsync("/api/onboarding", answers, Json);
        var second = await client.PostAsJsonAsync("/api/onboarding", answers, Json);
        var quests = await client.GetFromJsonAsync<List<QuestResponse>>("/api/quests", Json);
        var me = await client.GetFromJsonAsync<PlayerSummaryResponse>("/api/me", Json);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(["Read 10 pages", "Run 1 km"], quests!.Select(q => q.Title).Order());
        Assert.Equal("Run a 10k", me!.MainGoal);
    }

    [Fact]
    public async Task Onboarding_WithUnknownGoal_Returns400()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/onboarding", new OnboardingRequest { Goals = ["fly"] }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Contract_CanBeSignedOnce_WhileRunning()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var invalid = await client.PostAsJsonAsync("/api/me/contract", new AcceptContractRequest { Days = 45 }, Json);
        var signed = await client.PostAsJsonAsync("/api/me/contract", new AcceptContractRequest { Days = 30 }, Json);
        var again = await client.PostAsJsonAsync("/api/me/contract", new AcceptContractRequest { Days = 90 }, Json);
        var me = await client.GetFromJsonAsync<PlayerSummaryResponse>("/api/me", Json);

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, signed.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(30, me!.Contract!.Days);
        Assert.Equal(1, me.Contract.DayNumber);
    }

    [Fact]
    public async Task Ladder_PlacesANewPlayerAmongTheRivals()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var ladder = await client.GetFromJsonAsync<LadderResponse>("/api/me/ladder", Json);

        var you = Assert.Single(ladder!.Divisions.SelectMany(d => d.Entries), e => e.IsYou);
        Assert.Equal(100, ladder.Rating);
        Assert.Equal("Contender", ladder.Division);
        Assert.Equal(ladder.Position, you.Position);
        Assert.Equal(25, ladder.Total);
    }

    [Fact]
    public async Task Register_SameEmailTwice_Returns409()
    {
        var email = $"dup-{Guid.NewGuid():N}@example.com";
        await factory.CreateAuthenticatedClientAsync(email);

        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { Email = email.ToUpperInvariant(), Password = "Password123!", DisplayName = "Again" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401ProblemDetails()
    {
        var email = $"login-{Guid.NewGuid():N}@example.com";
        await factory.CreateAuthenticatedClientAsync(email);

        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task CreateQuest_Returns201WithLocation()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/quests", NewQuest(), Json);
        var created = await response.Content.ReadFromJsonAsync<QuestResponse>(Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/quests/{created!.Id}", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task CreateQuest_WithInvalidBody_Returns400WithFieldErrors()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        // Title too short, XP out of range, category missing.
        var response = await client.PostAsJsonAsync("/api/quests", new { title = "x", xpReward = 0, frequency = "Daily" });
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Title", problem!.Errors.Keys);
        Assert.Contains("XpReward", problem.Errors.Keys);
        Assert.Contains("Category", problem.Errors.Keys);
    }

    [Fact]
    public async Task CompleteQuest_IsIdempotent_OverHttp()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var quest = await (await client.PostAsJsonAsync("/api/quests", NewQuest(xp: 30), Json)).Content.ReadFromJsonAsync<QuestResponse>(Json);

        var first = await client.PostAsJsonAsync($"/api/quests/{quest!.Id}/complete", new { }, Json);
        var second = await client.PostAsJsonAsync($"/api/quests/{quest.Id}/complete", new { }, Json);
        var body = await second.Content.ReadFromJsonAsync<CompleteQuestResponse>(Json);
        var me = await client.GetFromJsonAsync<PlayerSummaryResponse>("/api/me", Json);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.True(body!.AlreadyCompleted);
        Assert.Equal(30, me!.TotalXp);
        Assert.Equal(1, me.Streak.Current);
    }

    [Fact]
    public async Task Players_CannotSeeOrChangeEachOthersQuests()
    {
        var alice = await factory.CreateAuthenticatedClientAsync();
        var bob = await factory.CreateAuthenticatedClientAsync();
        var aliceQuest = await (await alice.PostAsJsonAsync("/api/quests", NewQuest("Alice only"), Json)).Content.ReadFromJsonAsync<QuestResponse>(Json);

        var get = await bob.GetAsync($"/api/quests/{aliceQuest!.Id}");
        var complete = await bob.PostAsJsonAsync($"/api/quests/{aliceQuest.Id}/complete", new { }, Json);
        var delete = await bob.DeleteAsync($"/api/quests/{aliceQuest.Id}");
        var bobsList = await bob.GetFromJsonAsync<List<QuestResponse>>("/api/quests", Json);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, complete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.DoesNotContain(bobsList!, q => q.Title == "Alice only");
    }

    [Fact]
    public async Task DeactivatedQuest_IsHidden_AndCannotBeCompleted()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var quest = await (await client.PostAsJsonAsync("/api/quests", NewQuest("Old habit"), Json)).Content.ReadFromJsonAsync<QuestResponse>(Json);

        var delete = await client.DeleteAsync($"/api/quests/{quest!.Id}");
        var active = await client.GetFromJsonAsync<List<QuestResponse>>("/api/quests", Json);
        var all = await client.GetFromJsonAsync<List<QuestResponse>>("/api/quests?includeInactive=true", Json);
        var complete = await client.PostAsJsonAsync($"/api/quests/{quest.Id}/complete", new { }, Json);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.DoesNotContain(active!, q => q.Id == quest.Id);
        Assert.Contains(all!, q => q.Id == quest.Id && !q.IsActive);
        Assert.Equal(HttpStatusCode.Conflict, complete.StatusCode);
    }

    [Fact]
    public async Task History_PagesSortsAndFilters()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var quests = await client.GetFromJsonAsync<List<QuestResponse>>("/api/quests", Json);
        foreach (var quest in quests!)
        {
            await client.PostAsJsonAsync($"/api/quests/{quest.Id}/complete", new { }, Json);
        }

        var page = await client.GetFromJsonAsync<PagedResponse<CompletionResponse>>("/api/history?skip=0&take=2&sort=XpAsc", Json);
        var mindOnly = await client.GetFromJsonAsync<PagedResponse<CompletionResponse>>("/api/history?category=Mind", Json);
        var tooBig = await client.GetAsync("/api/history?take=500");

        Assert.Equal(4, page!.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.True(page.Items[0].XpAwarded <= page.Items[1].XpAwarded);
        Assert.All(mindOnly!.Items, c => Assert.Equal(QuestCategory.Mind, c.Category));
        Assert.Equal(HttpStatusCode.BadRequest, tooBig.StatusCode);
    }

    [Fact]
    public async Task WeeklyInsights_ReturnsSummaryAndSuggestions()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var insight = await client.GetFromJsonAsync<WeeklyInsightResponse>("/api/insights/weekly", Json);

        Assert.False(string.IsNullOrWhiteSpace(insight!.Summary));
        Assert.NotEmpty(insight.Suggestions);
        Assert.Equal(4, insight.XpByCategory.Count);
    }

    [Fact]
    public async Task Progress_CountsTodaysCompletion_InEveryRange()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var quest = await (await client.PostAsJsonAsync("/api/quests", NewQuest("Progress check", 40))).Content.ReadFromJsonAsync<QuestResponse>(Json);
        (await client.PostAsJsonAsync($"/api/quests/{quest!.Id}/complete", new { })).EnsureSuccessStatusCode();

        var week = await client.GetFromJsonAsync<ProgressResponse>("/api/insights/progress?range=Week", Json);
        var overall = await client.GetFromJsonAsync<ProgressResponse>("/api/insights/progress?range=Overall", Json);
        var bad = await client.GetAsync("/api/insights/progress?range=Decade");

        Assert.Equal(7, week!.Buckets.Count);
        Assert.True(week.TotalXp >= 40);
        Assert.Single(overall!.Buckets);
        Assert.Equal(week.TotalXp, overall.TotalXp);
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task Me_IncludesRank()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var me = await client.GetFromJsonAsync<PlayerSummaryResponse>("/api/me", Json);

        Assert.Equal(NextLevel.Api.Game.PlayerRank.E, me!.Rank.Current);
        Assert.Equal(5, me.Rank.NextRankLevel);
    }

    [Fact]
    public async Task Trials_StartListAndAbandon_OverHttp()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var start = await client.PostAsync("/api/trials/show-up-3/start", null);
        var locked = await client.PostAsync("/api/trials/century-300/start", null);
        var unknown = await client.PostAsync("/api/trials/no-such-trial/start", null);
        var board = await client.GetFromJsonAsync<TrialBoardResponse>("/api/trials", Json);
        var drop = await client.DeleteAsync($"/api/trials/active/{board!.Active.Single().Id}");

        Assert.Equal(HttpStatusCode.NoContent, start.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, drop.StatusCode);
    }

    [Fact]
    public async Task UnknownApiRoute_Returns404ProblemDetails()
    {
        var response = await factory.CreateClient().GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
