namespace SiteTrack.Api.Models;

/// <summary>A construction project (one job site).</summary>
public class Project
{
    public const int NameMaxLength = 120;
    public const int TextMaxLength = 100;

    public int Id { get; set; }

    public required string Name { get; set; }

    public required string Client { get; set; }

    /// <summary>City and state of the job site, e.g. "Denver, CO".</summary>
    public required string Location { get; set; }

    /// <summary>Name of the project manager.</summary>
    public required string Manager { get; set; }

    public ProjectStatus Status { get; set; } = ProjectStatus.Planning;

    public DateOnly StartDate { get; set; }

    public DateOnly TargetCompletion { get; set; }

    /// <summary>Approved budget in US dollars.</summary>
    public decimal Budget { get; set; }

    /// <summary>Cost to date in US dollars.</summary>
    public decimal Spent { get; set; }

    /// <summary>Physical completion, 0–100.</summary>
    public int ProgressPercent { get; set; }

    public List<Issue> Issues { get; set; } = [];

    /// <summary>Display code shown in the UI, derived from the id (PRJ-1001, PRJ-1002, …).</summary>
    public string Code => $"PRJ-{1000 + Id}";
}
