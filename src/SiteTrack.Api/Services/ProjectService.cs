using Microsoft.EntityFrameworkCore;
using SiteTrack.Api.Data;
using SiteTrack.Api.Dtos;
using SiteTrack.Api.Models;

namespace SiteTrack.Api.Services;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ProjectDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ProjectDto> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default);

    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}

public class ProjectService(SiteTrackDbContext db) : IProjectService
{
    public async Task<IReadOnlyList<ProjectDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var projects = await db.Projects.AsNoTracking().Include(p => p.Issues).ToListAsync(cancellationToken);

        // Sorted in memory: enums are stored as strings, so SQL ordering would be alphabetical.
        return projects
            .OrderBy(p => p.Status)
            .ThenBy(p => p.Name)
            .Select(ProjectDto.FromEntity)
            .ToList();
    }

    public async Task<ProjectDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.AsNoTracking().Include(p => p.Issues)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return project is null ? null : ProjectDto.FromEntity(project);
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var project = new Project
        {
            Name = request.Name.Trim(),
            Client = request.Client.Trim(),
            Location = request.Location.Trim(),
            Manager = request.Manager.Trim(),
            Status = ProjectStatus.Planning,
            StartDate = request.StartDate,
            TargetCompletion = request.TargetCompletion,
            Budget = request.Budget,
        };

        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);
        return ProjectDto.FromEntity(project);
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var projects = await db.Projects.AsNoTracking().Include(p => p.Issues).ToListAsync(cancellationToken);
        var openIssues = projects.SelectMany(p => p.Issues).Where(i => i.IsOpen).ToList();

        // SQLite cannot sum decimals, and the data set is small, so totals are computed in memory.
        return new DashboardDto(
            TotalProjects: projects.Count,
            ActiveProjects: projects.Count(p => p.Status == ProjectStatus.Active),
            TotalBudget: projects.Sum(p => p.Budget),
            TotalSpent: projects.Sum(p => p.Spent),
            OpenIssues: openIssues.Count,
            CriticalIssues: openIssues.Count(i => i.Priority == IssuePriority.Critical),
            OpenIssuesByTrade: Enum.GetValues<Trade>()
                .Select(t => new TradeIssueCount(t, openIssues.Count(i => i.Trade == t)))
                .OrderByDescending(t => t.Open)
                .ToList());
    }
}
