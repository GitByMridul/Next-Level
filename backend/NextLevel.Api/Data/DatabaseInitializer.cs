using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextLevel.Api.Models;

namespace NextLevel.Api.Data;

public static class DatabaseInitializer
{
    /// <summary>
    /// Applies pending EF Core migrations at startup (fine for a single-instance personal app;
    /// a multi-instance production system would run migrations as a separate deploy step).
    /// Optionally seeds a demo account when Seed:DemoData=true.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (config.GetValue("Database:MigrateOnStartup", true))
        {
            await db.Database.MigrateAsync();
        }

        if (config.GetValue("Seed:DemoData", false))
        {
            await DemoDataSeeder.SeedAsync(
                db,
                scope.ServiceProvider.GetRequiredService<IPasswordHasher<Player>>(),
                scope.ServiceProvider.GetRequiredService<TimeProvider>(),
                scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DemoDataSeeder)));
        }
    }
}
