namespace SiteTrack.Api.Models;

/// <summary>A punch-list item or site issue raised on a project.</summary>
public class Issue
{
    public const int TitleMaxLength = 200;
    public const int LocationMaxLength = 100;

    public int Id { get; set; }

    public int ProjectId { get; set; }

    public Project? Project { get; set; }

    public required string Title { get; set; }

    /// <summary>Where on site the issue is, e.g. "Level 3 · Grid C4".</summary>
    public required string Location { get; set; }

    public Trade Trade { get; set; } = Trade.General;

    public IssuePriority Priority { get; set; } = IssuePriority.Medium;

    public IssueStatus Status { get; set; } = IssueStatus.Open;

    /// <summary>UTC timestamp set by the server when the issue is raised.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>UTC timestamp set by the server when the issue moves to Resolved.</summary>
    public DateTime? ResolvedAt { get; set; }

    /// <summary>Optional date the fix is due; the issue is overdue once this date has passed while it is still open.</summary>
    public DateOnly? DueDate { get; set; }

    public bool IsOpen => Status != IssueStatus.Resolved;
}
