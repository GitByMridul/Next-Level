using System.ComponentModel.DataAnnotations;
using NextLevel.Api.Models;

namespace NextLevel.Api.Dtos.History;

public enum HistorySort
{
    DateDesc,
    DateAsc,
    XpDesc,
    XpAsc,
}

/// <summary>Query string of GET /api/history, bound with [FromQuery] and validated like a body.</summary>
public record HistoryQuery : IValidatableObject
{
    [Range(0, int.MaxValue)]
    public int Skip { get; init; }

    [Range(1, 100)]
    public int Take { get; init; } = 20;

    public HistorySort Sort { get; init; } = HistorySort.DateDesc;

    public QuestCategory? Category { get; init; }

    public int? QuestId { get; init; }

    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From is { } from && To is { } to && from > to)
        {
            yield return new ValidationResult("'from' must be on or before 'to'.", [nameof(From), nameof(To)]);
        }
    }
}

/// <summary>A page of results plus the total, so the UI can render a paginator.</summary>
public record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Skip, int Take);
