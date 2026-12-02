using System.ComponentModel.DataAnnotations;
using SiteTrack.Api.Models;

namespace SiteTrack.Api.Dtos;

public record ProjectDto(
    int Id,
    string Code,
    string Name,
    string Client,
    string Location,
    string Manager,
    ProjectStatus Status,
    DateOnly StartDate,
    DateOnly TargetCompletion,
    decimal Budget,
    decimal Spent,
    int ProgressPercent,
    int OpenIssues,
    int CriticalIssues)
{
    /// <summary>Maps a project; its <see cref="Project.Issues"/> must be loaded.</summary>
    public static ProjectDto FromEntity(Project p) => new(
        p.Id,
        p.Code,
        p.Name,
        p.Client,
        p.Location,
        p.Manager,
        p.Status,
        p.StartDate,
        p.TargetCompletion,
        p.Budget,
        p.Spent,
        p.ProgressPercent,
        p.Issues.Count(i => i.IsOpen),
        p.Issues.Count(i => i.IsOpen && i.Priority == IssuePriority.Critical));
}

public record CreateProjectRequest(
    [Required, MaxLength(Project.NameMaxLength)] string Name,
    [Required, MaxLength(Project.TextMaxLength)] string Client,
    [Required, MaxLength(Project.TextMaxLength)] string Location,
    [Required, MaxLength(Project.TextMaxLength)] string Manager,
    DateOnly StartDate,
    DateOnly TargetCompletion,
    [Range(typeof(decimal), "0", "10000000000")] decimal Budget) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TargetCompletion < StartDate)
        {
            yield return new ValidationResult(
                "Target completion must be on or after the start date.", [nameof(TargetCompletion)]);
        }
    }
}

public record DashboardDto(
    int TotalProjects,
    int ActiveProjects,
    decimal TotalBudget,
    decimal TotalSpent,
    int OpenIssues,
    int CriticalIssues,
    IReadOnlyList<TradeIssueCount> OpenIssuesByTrade);

public record TradeIssueCount(Trade Trade, int Open);
