using SiteTrack.Api.Models;

namespace SiteTrack.Api.Data;

/// <summary>Fills an empty database with realistic sample projects and site issues.</summary>
public static class SeedData
{
    public static void Initialize(SiteTrackDbContext db, TimeProvider timeProvider)
    {
        db.Database.EnsureCreated();

        if (db.Projects.Any())
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        Issue Raised(string title, string location, Trade trade, IssuePriority priority, IssueStatus status, int daysAgo, int? dueInDays = null) => new()
        {
            DueDate = dueInDays is null ? null : today.AddDays(dueInDays.Value),
            Title = title,
            Location = location,
            Trade = trade,
            Priority = priority,
            Status = status,
            CreatedAt = now.AddDays(-daysAgo),
            ResolvedAt = status == IssueStatus.Resolved ? now.AddDays(-daysAgo / 2) : null,
        };

        db.Projects.AddRange(
            new Project
            {
                Name = "Harbor Point Medical Center",
                Client = "Harbor Point Health",
                Location = "Denver, CO",
                Manager = "Priya Raman",
                Status = ProjectStatus.Active,
                StartDate = today.AddMonths(-14),
                TargetCompletion = today.AddMonths(9),
                Budget = 48_500_000m,
                Spent = 29_100_000m,
                ProgressPercent = 62,
                Issues =
                [
                    Raised("Fire damper missing at duct penetration", "Level 2 · Corridor B", Trade.Hvac, IssuePriority.Critical, IssueStatus.Open, 3, dueInDays: -1),
                    Raised("Honeycombing on shear wall pour", "Level 1 · Grid D2", Trade.Concrete, IssuePriority.High, IssueStatus.InProgress, 9, dueInDays: 5),
                    Raised("Panel schedule labels missing", "Level 3 · Electrical room", Trade.Electrical, IssuePriority.Medium, IssueStatus.Open, 5, dueInDays: 14),
                    Raised("Drywall crack above door frame", "Level 4 · Room 412", Trade.Finishes, IssuePriority.Low, IssueStatus.Resolved, 20, dueInDays: -10),
                ],
            },
            new Project
            {
                Name = "Westgate Office Tower",
                Client = "Westgate Holdings",
                Location = "Austin, TX",
                Manager = "Marcus Lee",
                Status = ProjectStatus.Active,
                StartDate = today.AddMonths(-8),
                TargetCompletion = today.AddMonths(16),
                Budget = 72_000_000m,
                Spent = 25_400_000m,
                ProgressPercent = 38,
                Issues =
                [
                    Raised("Steel beam connection bolts not torqued", "Level 9 · Grid F7", Trade.Steel, IssuePriority.Critical, IssueStatus.Open, 1),
                    Raised("Sleeve missing for riser pipe", "Level 6 · Core", Trade.Plumbing, IssuePriority.High, IssueStatus.Open, 4, dueInDays: 7),
                    Raised("Guardrail gap at slab edge", "Level 10 · East edge", Trade.General, IssuePriority.Critical, IssueStatus.Resolved, 12),
                ],
            },
            new Project
            {
                Name = "Maple Ridge Elementary School",
                Client = "Maple Ridge School District",
                Location = "Portland, OR",
                Manager = "Elena Ortiz",
                Status = ProjectStatus.Active,
                StartDate = today.AddMonths(-18),
                TargetCompletion = today.AddMonths(2),
                Budget = 21_000_000m,
                Spent = 18_900_000m,
                ProgressPercent = 85,
                Issues =
                [
                    Raised("Classroom ceiling tiles stained", "Wing A · Room 104", Trade.Finishes, IssuePriority.Medium, IssueStatus.Open, 6),
                    Raised("Water heater relief valve leaking", "Mechanical room", Trade.Plumbing, IssuePriority.High, IssueStatus.InProgress, 2),
                    Raised("Gym floor finish scuffed", "Gymnasium", Trade.Finishes, IssuePriority.Low, IssueStatus.Open, 8),
                ],
            },
            new Project
            {
                Name = "Lakeside Logistics Hub",
                Client = "Lakeside Freight Co.",
                Location = "Columbus, OH",
                Manager = "Daniel Kim",
                Status = ProjectStatus.Planning,
                StartDate = today.AddMonths(1),
                TargetCompletion = today.AddMonths(20),
                Budget = 34_000_000m,
                Spent = 1_200_000m,
                ProgressPercent = 5,
                Issues =
                [
                    Raised("Geotech report flags soft soil at dock", "Site · Truck court", Trade.Concrete, IssuePriority.High, IssueStatus.Open, 10),
                ],
            },
            new Project
            {
                Name = "Civic Library Renovation",
                Client = "City of Madison",
                Location = "Madison, WI",
                Manager = "Sarah Okafor",
                Status = ProjectStatus.Completed,
                StartDate = today.AddMonths(-20),
                TargetCompletion = today.AddMonths(-1),
                Budget = 9_800_000m,
                Spent = 9_600_000m,
                ProgressPercent = 100,
                Issues =
                [
                    Raised("Reading room lighting flicker", "Level 1 · Reading room", Trade.Electrical, IssuePriority.Medium, IssueStatus.Resolved, 40),
                ],
            });

        db.SaveChanges();
    }
}
