using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace NextLevel.Api.Tests.Support;

/// <summary>
/// Boots the real API in memory (real middleware, routing, auth, EF Core) with test configuration:
/// its own throwaway SQLite file, a test JWT key and no rate limit.
/// </summary>
public sealed class NextLevelApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"nextlevel-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseSetting("Jwt:SigningKey", "test-signing-key-that-is-at-least-32-characters-long");
        builder.UseSetting("RateLimiting:AuthPermitsPerMinute", "1000");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools(); // release the file handle before deleting
        File.Delete(_dbPath);
    }
}
