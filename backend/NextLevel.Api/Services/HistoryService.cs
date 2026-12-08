using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Data;
using NextLevel.Api.Dtos.Completions;
using NextLevel.Api.Dtos.History;

namespace NextLevel.Api.Services;

/// <summary>Paged, sorted, filtered completion log.</summary>
public class HistoryService(AppDbContext db)
{
    public async Task<PagedResponse<CompletionResponse>> GetAsync(int playerId, HistoryQuery query)
    {
        // Build the query step by step. Because this is IQueryable (not IEnumerable),
        // every filter becomes part of the SQL WHERE clause instead of running in memory.
        var completions = db.QuestCompletions.AsNoTracking().Where(c => c.PlayerId == playerId);

        if (query.Category is { } category)
        {
            completions = completions.Where(c => c.Quest!.Category == category);
        }

        if (query.QuestId is { } questId)
        {
            completions = completions.Where(c => c.QuestId == questId);
        }

        if (query.From is { } from)
        {
            completions = completions.Where(c => c.LocalDate >= from);
        }

        if (query.To is { } to)
        {
            completions = completions.Where(c => c.LocalDate <= to);
        }

        var totalCount = await completions.CountAsync();

        // Id as tie-breaker gives a stable order, so items don't jump between pages.
        completions = query.Sort switch
        {
            HistorySort.DateAsc => completions.OrderBy(c => c.LocalDate).ThenBy(c => c.Id),
            HistorySort.XpDesc => completions.OrderByDescending(c => c.XpAwarded).ThenByDescending(c => c.Id),
            HistorySort.XpAsc => completions.OrderBy(c => c.XpAwarded).ThenBy(c => c.Id),
            _ => completions.OrderByDescending(c => c.LocalDate).ThenByDescending(c => c.Id),
        };

        // Projecting with Select joins the quest title in the same SQL query.
        // Loading completions and then each quest separately would be the classic N+1 problem.
        var items = await completions
            .Skip(query.Skip)
            .Take(query.Take)
            .Select(c => new CompletionResponse(
                c.Id, c.QuestId, c.Quest!.Title, c.Quest.Category, c.LocalDate, c.Amount, c.XpAwarded, c.CompletedAtUtc))
            .ToListAsync();

        return new PagedResponse<CompletionResponse>(items, totalCount, query.Skip, query.Take);
    }
}
