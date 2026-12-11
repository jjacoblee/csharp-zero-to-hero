using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TaskTracker.Api.Domain;

namespace TaskTracker.Api.Data;

public sealed class TaskDb(DbContextOptions<TaskDb> options) : DbContext(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>(task =>
        {
            task.Property(t => t.Title).IsRequired().HasMaxLength(200);
            task.Property(t => t.Notes).HasMaxLength(4000);
            task.Property(t => t.Priority).HasConversion<string>().HasMaxLength(16);   // readable in the database
            task.HasIndex(t => new { t.CompletedAt, t.DueAt });                        // serves the status filters
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite stores DateTime as text and hands it back with Kind=Unspecified. We only ever store
        // UTC, so say so on the way out; otherwise JSON loses its trailing "Z".
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        toDb => toDb.ToUniversalTime(),
        fromDb => DateTime.SpecifyKind(fromDb, DateTimeKind.Utc));
}

public static class DatabaseInitializer
{
    /// <summary>
    /// Creates the schema if it is missing. Fine for a learning project; a real service applies
    /// migrations from its deployment pipeline (see modules/10-efcore and the capstone challenges).
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TaskDb>().Database.EnsureCreatedAsync();
    }
}
