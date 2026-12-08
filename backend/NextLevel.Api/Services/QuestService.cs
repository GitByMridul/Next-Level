using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Data;
using NextLevel.Api.Dtos.Quests;
using NextLevel.Api.Models;

namespace NextLevel.Api.Services;

/// <summary>
/// Quest CRUD. Every query is filtered by playerId, so a player can never read or change
/// someone else's quests: a foreign id simply looks "not found" (404, not 403, so ids don't leak).
/// </summary>
public class QuestService(AppDbContext db, TimeProvider time)
{
    public async Task<IReadOnlyList<QuestResponse>> GetAllAsync(int playerId, bool includeInactive)
    {
        // IQueryable: the Where/OrderBy/Select below are translated into ONE SQL query
        // and nothing runs until ToListAsync (deferred execution).
        var query = db.Quests.AsNoTracking().Where(q => q.PlayerId == playerId);
        if (!includeInactive)
        {
            query = query.Where(q => q.IsActive);
        }

        return await query
            .OrderBy(q => q.Category).ThenBy(q => q.Title)
            .Select(q => new QuestResponse(q.Id, q.Title, q.Category, q.XpReward, q.Frequency, q.DailyTarget, q.IsActive))
            .ToListAsync();
    }

    public async Task<QuestResponse?> GetByIdAsync(int playerId, int id)
    {
        var quest = await db.Quests.AsNoTracking().FirstOrDefaultAsync(q => q.Id == id && q.PlayerId == playerId);
        return quest?.ToResponse();
    }

    public async Task<QuestResponse> CreateAsync(int playerId, CreateQuestRequest request)
    {
        var quest = new Quest
        {
            PlayerId = playerId,
            Title = request.Title.Trim(),
            Category = request.Category!.Value, // validation guarantees a value
            XpReward = request.XpReward,
            Frequency = request.Frequency!.Value,
            DailyTarget = request.DailyTarget,
            IsActive = true,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime,
        };

        db.Quests.Add(quest);
        await db.SaveChangesAsync();
        return quest.ToResponse();
    }

    public async Task<QuestResponse?> UpdateAsync(int playerId, int id, UpdateQuestRequest request)
    {
        // Tracked query (no AsNoTracking): EF watches the entity and SaveChanges writes only what changed.
        var quest = await db.Quests.FirstOrDefaultAsync(q => q.Id == id && q.PlayerId == playerId);
        if (quest is null)
        {
            return null;
        }

        quest.Title = request.Title.Trim();
        quest.Category = request.Category!.Value;
        quest.XpReward = request.XpReward;
        quest.Frequency = request.Frequency!.Value;
        quest.DailyTarget = request.DailyTarget;
        await db.SaveChangesAsync();
        return quest.ToResponse();
    }

    /// <summary>Re-enables a deactivated quest.</summary>
    public async Task<QuestResponse?> ReactivateAsync(int playerId, int id) => await SetActiveAsync(playerId, id, true);

    /// <summary>Soft delete. Completions (and the XP they gave) stay.</summary>
    public async Task<bool> DeactivateAsync(int playerId, int id) => await SetActiveAsync(playerId, id, false) is not null;

    private async Task<QuestResponse?> SetActiveAsync(int playerId, int id, bool isActive)
    {
        var quest = await db.Quests.FirstOrDefaultAsync(q => q.Id == id && q.PlayerId == playerId);
        if (quest is null)
        {
            return null;
        }

        quest.IsActive = isActive;
        await db.SaveChangesAsync();
        return quest.ToResponse();
    }
}
