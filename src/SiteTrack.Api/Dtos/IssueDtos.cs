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
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var timeProvider = validationContext.GetService(typeof(TimeProvider)) as TimeProvider ?? TimeProvider.System;
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        if (DueDate is { } dueDate && dueDate < today)
        {
            yield return new ValidationResult("Due date cannot be in the past.", [nameof(DueDate)]);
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
