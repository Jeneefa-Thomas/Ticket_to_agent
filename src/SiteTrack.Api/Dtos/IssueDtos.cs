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
    DateTime? ResolvedAt)
{
    public static IssueDto FromEntity(Issue i) =>
        new(i.Id, i.ProjectId, i.Title, i.Location, i.Trade, i.Priority, i.Status, i.CreatedAt, i.ResolvedAt);
}

public record CreateIssueRequest(
    [Required, MaxLength(Issue.TitleMaxLength)] string Title,
    [Required, MaxLength(Issue.LocationMaxLength)] string Location,
    [EnumDataType(typeof(Trade))] Trade Trade = Trade.General,
    [EnumDataType(typeof(IssuePriority))] IssuePriority Priority = IssuePriority.Medium);

public record UpdateIssueRequest(
    [Required, MaxLength(Issue.TitleMaxLength)] string Title,
    [Required, MaxLength(Issue.LocationMaxLength)] string Location,
    [EnumDataType(typeof(Trade))] Trade Trade,
    [EnumDataType(typeof(IssuePriority))] IssuePriority Priority,
    [EnumDataType(typeof(IssueStatus))] IssueStatus Status);
