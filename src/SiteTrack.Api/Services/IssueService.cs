using Microsoft.EntityFrameworkCore;
using SiteTrack.Api.Data;
using SiteTrack.Api.Dtos;
using SiteTrack.Api.Models;

namespace SiteTrack.Api.Services;

public interface IIssueService
{
    /// <returns>The project's issues, or <c>null</c> if no project has the given id.</returns>
    Task<IReadOnlyList<IssueDto>?> GetForProjectAsync(int projectId, CancellationToken cancellationToken = default);

    Task<IssueDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <returns>The new issue, or <c>null</c> if no project has the given id.</returns>
    Task<IssueDto?> CreateAsync(int projectId, CreateIssueRequest request, CancellationToken cancellationToken = default);

    /// <returns>The updated issue, or <c>null</c> if no issue has the given id.</returns>
    Task<IssueDto?> UpdateAsync(int id, UpdateIssueRequest request, CancellationToken cancellationToken = default);

    /// <returns><c>true</c> if the issue was deleted, <c>false</c> if no issue has the given id.</returns>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class IssueService(SiteTrackDbContext db, TimeProvider timeProvider) : IIssueService
{
    public async Task<IReadOnlyList<IssueDto>?> GetForProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return null;
        }

        var issues = await db.Issues.AsNoTracking().Where(i => i.ProjectId == projectId).ToListAsync(cancellationToken);

        // Open issues first, most severe first, newest first (sorted in memory: enums are stored as strings).
        return issues
            .OrderBy(i => i.Status == IssueStatus.Resolved)
            .ThenByDescending(i => i.Priority)
            .ThenByDescending(i => i.CreatedAt)
            .Select(IssueDto.FromEntity)
            .ToList();
    }

    public async Task<IssueDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var issue = await db.Issues.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        return issue is null ? null : IssueDto.FromEntity(issue);
    }

    public async Task<IssueDto?> CreateAsync(int projectId, CreateIssueRequest request, CancellationToken cancellationToken = default)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return null;
        }

        var issue = new Issue
        {
            ProjectId = projectId,
            Title = request.Title.Trim(),
            Location = request.Location.Trim(),
            Trade = request.Trade,
            Priority = request.Priority,
            Status = IssueStatus.Open,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
            DueDate = request.DueDate,
        };

        db.Issues.Add(issue);
        await db.SaveChangesAsync(cancellationToken);
        return IssueDto.FromEntity(issue);
    }

    public async Task<IssueDto?> UpdateAsync(int id, UpdateIssueRequest request, CancellationToken cancellationToken = default)
    {
        var issue = await db.Issues.FindAsync([id], cancellationToken);
        if (issue is null)
        {
            return null;
        }

        if (request.Status == IssueStatus.Resolved && issue.Status != IssueStatus.Resolved)
        {
            issue.ResolvedAt = timeProvider.GetUtcNow().UtcDateTime;
        }
        else if (request.Status != IssueStatus.Resolved)
        {
            issue.ResolvedAt = null;
        }

        issue.Title = request.Title.Trim();
        issue.Location = request.Location.Trim();
        issue.Trade = request.Trade;
        issue.Priority = request.Priority;
        issue.Status = request.Status;
        issue.DueDate = request.DueDate;
        await db.SaveChangesAsync(cancellationToken);
        return IssueDto.FromEntity(issue);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var issue = await db.Issues.FindAsync([id], cancellationToken);
        if (issue is null)
        {
            return false;
        }

        db.Issues.Remove(issue);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
