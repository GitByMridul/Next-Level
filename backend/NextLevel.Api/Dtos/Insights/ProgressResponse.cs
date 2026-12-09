using NextLevel.Api.Game;

namespace NextLevel.Api.Dtos.Insights;

public record ProgressResponse(ProgressRange Range, int TotalXp, int TotalCompletions, IReadOnlyList<ProgressBucket> Buckets);
