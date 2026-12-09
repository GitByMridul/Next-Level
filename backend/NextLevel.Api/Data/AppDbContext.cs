using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NextLevel.Api.Models;

namespace NextLevel.Api.Data;

/// <summary>
/// The EF Core unit of work. Registered as Scoped: one instance per HTTP request.
/// Services use it directly (no extra repository layer: DbSet already is a repository).
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Quest> Quests => Set<Quest>();
    public DbSet<QuestCompletion> QuestCompletions => Set<QuestCompletion>();
    public DbSet<DailyClear> DailyClears => Set<DailyClear>();
    public DbSet<PlayerTrial> PlayerTrials => Set<PlayerTrial>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite has no real date-time type, so values come back with Kind=Unspecified and would be
        // serialized without a "Z". This converter marks every DateTime read from the DB as UTC.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Player>(player =>
        {
            player.HasIndex(p => p.Email).IsUnique();
            player.Property(p => p.Email).HasMaxLength(256);
            player.Property(p => p.DisplayName).HasMaxLength(40);
            player.Property(p => p.TimeZoneId).HasMaxLength(64);
            player.Property(p => p.MainGoal).HasMaxLength(120);
        });

        modelBuilder.Entity<Quest>(quest =>
        {
            quest.Property(q => q.Title).HasMaxLength(100);
            // Enums stored as text ("Body") so the database is readable and reordering the enum is safe.
            quest.Property(q => q.Category).HasConversion<string>().HasMaxLength(20);
            quest.Property(q => q.Frequency).HasConversion<string>().HasMaxLength(20);
            quest.HasOne(q => q.Player).WithMany(p => p.Quests).HasForeignKey(q => q.PlayerId).OnDelete(DeleteBehavior.Cascade);
            quest.HasIndex(q => new { q.PlayerId, q.IsActive });
        });

        modelBuilder.Entity<QuestCompletion>(completion =>
        {
            // The idempotency guarantee: one completion per quest per local day.
            completion.HasIndex(c => new { c.QuestId, c.LocalDate }).IsUnique();
            completion.HasIndex(c => new { c.PlayerId, c.LocalDate });
            completion.HasOne(c => c.Quest).WithMany(q => q.Completions).HasForeignKey(c => c.QuestId).OnDelete(DeleteBehavior.Cascade);
            // Restrict (not cascade) avoids two cascade paths from Player, which SQL Server would reject.
            completion.HasOne<Player>().WithMany().HasForeignKey(c => c.PlayerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DailyClear>(clear =>
        {
            // One bonus per player per day, enforced by the database (same idempotency idea as completions).
            clear.HasIndex(c => new { c.PlayerId, c.LocalDate }).IsUnique();
            clear.HasOne<Player>().WithMany().HasForeignKey(c => c.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlayerTrial>(trial =>
        {
            trial.Property(t => t.TrialKey).HasMaxLength(40);
            trial.Property(t => t.State).HasConversion<string>().HasMaxLength(20);
            trial.HasIndex(t => new { t.PlayerId, t.State });
            trial.HasOne<Player>().WithMany().HasForeignKey(t => t.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        toDb => toDb.ToUniversalTime(),
        fromDb => DateTime.SpecifyKind(fromDb, DateTimeKind.Utc));
}
