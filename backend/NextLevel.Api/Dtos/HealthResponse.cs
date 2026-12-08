namespace NextLevel.Api.Dtos;

/// <summary>Response for GET /api/health. Lets the frontend check that the API is reachable.</summary>
public record HealthResponse(string Status, DateTime ServerTimeUtc);
