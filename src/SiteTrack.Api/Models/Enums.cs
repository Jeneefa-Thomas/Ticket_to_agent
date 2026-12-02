namespace SiteTrack.Api.Models;

public enum ProjectStatus
{
    Planning,
    Active,
    OnHold,
    Completed,
}

public enum IssueStatus
{
    Open,
    InProgress,
    Resolved,
}

public enum IssuePriority
{
    Low,
    Medium,
    High,
    Critical,
}

/// <summary>The construction trade responsible for fixing an issue.</summary>
public enum Trade
{
    General,
    Concrete,
    Steel,
    Electrical,
    Plumbing,
    Hvac,
    Finishes,
}
