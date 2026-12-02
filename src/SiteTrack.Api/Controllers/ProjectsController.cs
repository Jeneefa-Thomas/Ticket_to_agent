using Microsoft.AspNetCore.Mvc;
using SiteTrack.Api.Dtos;
using SiteTrack.Api.Services;

namespace SiteTrack.Api.Controllers;

[ApiController]
[Route("api/projects")]
public class ProjectsController(IProjectService projects, IIssueService issues) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await projects.GetAllAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjectDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(id, cancellationToken);
        return project is null ? NotFound() : Ok(project);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectDto>> Create(CreateProjectRequest request, CancellationToken cancellationToken)
    {
        var project = await projects.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
    }

    [HttpGet("{id:int}/issues")]
    public async Task<ActionResult<IReadOnlyList<IssueDto>>> GetIssues(int id, CancellationToken cancellationToken)
    {
        var list = await issues.GetForProjectAsync(id, cancellationToken);
        return list is null ? NotFound() : Ok(list);
    }

    [HttpPost("{id:int}/issues")]
    public async Task<ActionResult<IssueDto>> CreateIssue(int id, CreateIssueRequest request, CancellationToken cancellationToken)
    {
        var issue = await issues.CreateAsync(id, request, cancellationToken);
        return issue is null
            ? NotFound()
            : CreatedAtAction(nameof(IssuesController.GetById), "Issues", new { id = issue.Id }, issue);
    }
}
