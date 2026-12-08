namespace NextLevel.Api.Tests.Support;

/// <summary>A clock frozen at a chosen instant. Tests move it explicitly with <see cref="Now"/>.</summary>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
