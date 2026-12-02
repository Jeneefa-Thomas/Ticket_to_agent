using System.ComponentModel.DataAnnotations;
using SiteTrack.Api.Models;

namespace SiteTrack.Api.Dtos;

public record IssueDto(
    int Id,
    int ProjectId,
    string Title,
    string Location,
    Trade Trade,
    IssuePriority Priority,
    IssueStatus Status,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    DateOnly? DueDate)
{
    public static IssueDto FromEntity(Issue i) =>
        new(i.Id, i.ProjectId, i.Title, i.Location, i.Trade, i.Priority, i.Status, i.CreatedAt, i.ResolvedAt, i.DueDate);
}

public record CreateIssueRequest(
    [Required, MaxLength(Issue.TitleMaxLength)] string Title,
    [Required, MaxLength(Issue.LocationMaxLength)] string Location,
    [EnumDataType(typeof(Trade))] Trade Trade = Trade.General,
    [EnumDataType(typeof(IssuePriority))] IssuePriority Priority = IssuePriority.Medium,
    DateOnly? DueDate = null) : IValidatableObject
{
    /// <summary>A new issue can't be due before today (UTC). Today itself is allowed.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueDate is null)
        {
            yield break;
        }

        var timeProvider = validationContext.GetService(typeof(TimeProvider)) as TimeProvider ?? TimeProvider.System;
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (DueDate < today)
        {
            yield return new ValidationResult("The due date cannot be in the past.", [nameof(DueDate)]);
        }
    }
}

public record UpdateIssueRequest(
    [Required, MaxLength(Issue.TitleMaxLength)] string Title,
    [Required, MaxLength(Issue.LocationMaxLength)] string Location,
    [EnumDataType(typeof(Trade))] Trade Trade,
    [EnumDataType(typeof(IssuePriority))] IssuePriority Priority,
    [EnumDataType(typeof(IssueStatus))] IssueStatus Status,
    DateOnly? DueDate = null);
