using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SiteTrack.Api.Models;

namespace SiteTrack.Api.Data;

public class SiteTrackDbContext(DbContextOptions<SiteTrackDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Issue> Issues => Set<Issue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(project =>
        {
            project.Ignore(p => p.Code);
            project.Property(p => p.Name).IsRequired().HasMaxLength(Project.NameMaxLength);
            project.Property(p => p.Client).IsRequired().HasMaxLength(Project.TextMaxLength);
            project.Property(p => p.Location).IsRequired().HasMaxLength(Project.TextMaxLength);
            project.Property(p => p.Manager).IsRequired().HasMaxLength(Project.TextMaxLength);
            project.Property(p => p.Status).HasConversion<string>();
            project.HasMany(p => p.Issues).WithOne(i => i.Project).HasForeignKey(i => i.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Issue>(issue =>
        {
            issue.Ignore(i => i.IsOpen);
            issue.Property(i => i.Title).IsRequired().HasMaxLength(Issue.TitleMaxLength);
            issue.Property(i => i.Location).IsRequired().HasMaxLength(Issue.LocationMaxLength);
            issue.Property(i => i.Trade).HasConversion<string>();
            issue.Property(i => i.Priority).HasConversion<string>();
            issue.Property(i => i.Status).HasConversion<string>();
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite has no date type; mark every DateTime read back from the database as UTC.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value.ToUniversalTime(),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private sealed class NullableUtcDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
        value => value.HasValue ? value.Value.ToUniversalTime() : null,
        value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null);
}
